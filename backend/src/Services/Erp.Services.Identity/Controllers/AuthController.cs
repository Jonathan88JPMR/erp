using Erp.Services.Identity.Domain;
using Erp.Services.Identity.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Identity.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IdentityDbContext _db;
    private readonly TokenService _tokens;
    private readonly PasswordHasher<ApplicationUser> _hasher = new();

    public AuthController(IdentityDbContext db, TokenService tokens)
    {
        _db = db;
        _tokens = tokens;
    }

    public record LoginRequest(string Username, string Password);
    public record RegisterRequest(string Username, string Email, string Password, Guid? TenantId);
    public record RefreshRequest(string RefreshToken);
    public record LogoutRequest(string RefreshToken);

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Username == request.Username, ct);
        if (user is null || !user.IsActive)
            return Unauthorized(new { error = "Credenciales inválidas." });

        var result = _hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (result == PasswordVerificationResult.Failed)
            return Unauthorized(new { error = "Credenciales inválidas." });

        var (token, refreshToken, tenants) = await IssueTokensAsync(user, ct);
        return Ok(new { token, refreshToken, user = new { user.Id, user.Username, user.Email }, tenants });
    }

    /// <summary>Rota el refresh token y emite un nuevo JWT.</summary>
    [AllowAnonymous]
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh([FromBody] RefreshRequest request, CancellationToken ct)
    {
        var stored = await _db.RefreshTokens
            .FirstOrDefaultAsync(r => r.Token == request.RefreshToken, ct);
        if (stored is null || !stored.IsActive)
            return Unauthorized(new { error = "Refresh token inválido o expirado." });

        var user = await _db.Users.FindAsync([stored.UserId], ct);
        if (user is null || !user.IsActive)
            return Unauthorized(new { error = "Usuario inactivo." });

        var (token, refreshToken, tenants) = await IssueTokensAsync(user, ct, rotateFrom: stored);
        return Ok(new { token, refreshToken, tenants });
    }

    /// <summary>Revoca el refresh token (logout).</summary>
    [HttpPost("logout")]
    public async Task<IActionResult> Logout([FromBody] LogoutRequest request, CancellationToken ct)
    {
        var stored = await _db.RefreshTokens
            .FirstOrDefaultAsync(r => r.Token == request.RefreshToken, ct);
        if (stored is not null)
        {
            stored.RevokedAtUtc = DateTime.UtcNow;
            await _db.SaveChangesAsync(ct);
        }
        return NoContent();
    }

    [AllowAnonymous]
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request, CancellationToken ct)
    {
        if (await _db.Users.AnyAsync(u => u.Username == request.Username, ct))
            return Conflict(new { error = "El usuario ya existe." });

        var user = new ApplicationUser
        {
            Username = request.Username,
            Email = request.Email,
            TenantId = request.TenantId ?? Guid.Empty
        };
        user.PasswordHash = _hasher.HashPassword(user, request.Password);
        _db.Users.Add(user);

        if (request.TenantId is { } tenantId)
            _db.UserTenantAccesses.Add(new UserTenantAccess { UserId = user.Id, TenantId = tenantId });

        await _db.SaveChangesAsync(ct);
        return Created($"/api/users/{user.Id}", new { user.Id, user.Username });
    }

    private async Task<(string Token, string RefreshToken, List<Guid> Tenants)> IssueTokensAsync(
        ApplicationUser user, CancellationToken ct, RefreshToken? rotateFrom = null)
    {
        var roleIds = await _db.UserRoles.Where(ur => ur.UserId == user.Id)
            .Select(ur => ur.RoleId).ToListAsync(ct);
        var roles = await _db.Roles.Where(r => roleIds.Contains(r.Id))
            .Select(r => r.Name).ToListAsync(ct);
        var permissions = await _db.RolePermissions.Where(rp => roleIds.Contains(rp.RoleId))
            .Select(rp => rp.Code).Distinct().ToListAsync(ct);
        var tenants = await _db.UserTenantAccesses.Where(t => t.UserId == user.Id)
            .Select(t => t.TenantId).ToListAsync(ct);

        var refresh = _tokens.CreateRefreshToken(user.Id);
        _db.RefreshTokens.Add(refresh);

        if (rotateFrom is not null)
        {
            rotateFrom.RevokedAtUtc = DateTime.UtcNow;
            rotateFrom.ReplacedByToken = refresh.Token;
        }

        var token = _tokens.CreateToken(user, roles, permissions, tenants);
        await _db.SaveChangesAsync(ct);

        return (token, refresh.Token, tenants);
    }
}
