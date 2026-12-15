using Erp.Infrastructure.Security;
using Erp.Infrastructure.Tenancy;
using Erp.Services.Identity.Domain;
using Erp.Services.Identity.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Identity.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    private readonly IdentityDbContext _db;
    private readonly ITenantContext _tenant;
    private readonly PasswordHasher<ApplicationUser> _hasher = new();

    public UsersController(IdentityDbContext db, ITenantContext tenant)
    {
        _db = db;
        _tenant = tenant;
    }

    public record UserDto(Guid Id, string Username, string Email, bool IsActive, List<string> Roles);
    public record CreateUserRequest(string Username, string Email, string Password, List<Guid>? RoleIds);
    public record UpdateUserRequest(string? Email, bool? IsActive, string? Password, List<Guid>? RoleIds);

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
        => Ok(await ProjectUsers(_db.Users.AsQueryable()).ToListAsync(ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var dto = await ProjectUsers(_db.Users.Where(u => u.Id == id)).FirstOrDefaultAsync(ct);
        return dto is null ? NotFound() : Ok(dto);
    }

    [HttpPost]
    [RequirePermission("identity.users.manage")]
    public async Task<IActionResult> Create([FromBody] CreateUserRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
            return BadRequest(new { error = "Username y Password son obligatorios." });
        if (await _db.Users.AnyAsync(u => u.Username == request.Username, ct))
            return Conflict(new { error = $"El usuario '{request.Username}' ya existe." });

        var user = new ApplicationUser { Username = request.Username, Email = request.Email };
        user.PasswordHash = _hasher.HashPassword(user, request.Password);
        _db.Users.Add(user);
        await _db.SaveChangesAsync(ct); // persiste y asigna TenantId/Id

        _db.UserTenantAccesses.Add(new UserTenantAccess { UserId = user.Id, TenantId = _tenant.TenantId });
        foreach (var roleId in await ValidRoleIds(request.RoleIds, ct))
            _db.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = roleId });
        await _db.SaveChangesAsync(ct);

        var dto = await ProjectUsers(_db.Users.Where(u => u.Id == user.Id)).FirstAsync(ct);
        return CreatedAtAction(nameof(GetById), new { id = user.Id }, dto);
    }

    [HttpPut("{id:guid}")]
    [RequirePermission("identity.users.manage")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateUserRequest request, CancellationToken ct)
    {
        var user = await _db.Users.FindAsync([id], ct);
        if (user is null) return NotFound();

        if (request.Email is not null) user.Email = request.Email;
        if (request.IsActive.HasValue) user.IsActive = request.IsActive.Value;
        if (!string.IsNullOrWhiteSpace(request.Password))
            user.PasswordHash = _hasher.HashPassword(user, request.Password);

        if (request.RoleIds is not null)
        {
            _db.UserRoles.RemoveRange(_db.UserRoles.Where(r => r.UserId == id));
            foreach (var roleId in await ValidRoleIds(request.RoleIds, ct))
                _db.UserRoles.Add(new UserRole { UserId = id, RoleId = roleId });
        }

        await _db.SaveChangesAsync(ct);
        var dto = await ProjectUsers(_db.Users.Where(u => u.Id == id)).FirstAsync(ct);
        return Ok(dto);
    }

    private IQueryable<UserDto> ProjectUsers(IQueryable<ApplicationUser> query)
        => query.Select(u => new UserDto(
            u.Id, u.Username, u.Email, u.IsActive,
            _db.UserRoles.Where(r => r.UserId == u.Id)
                .Join(_db.Roles, r => r.RoleId, role => role.Id, (_, role) => role.Name)
                .ToList()));

    private async Task<List<Guid>> ValidRoleIds(List<Guid>? roleIds, CancellationToken ct)
        => roleIds is null ? []
            : await _db.Roles.Where(r => roleIds.Contains(r.Id)).Select(r => r.Id).ToListAsync(ct);
}
