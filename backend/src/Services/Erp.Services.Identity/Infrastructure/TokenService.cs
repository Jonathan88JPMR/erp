using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Erp.Services.Identity.Domain;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace Erp.Services.Identity.Infrastructure;

public class TokenService(IConfiguration configuration)
{
    public string CreateToken(ApplicationUser user, IEnumerable<string> roles,
        IEnumerable<string> permissions, IEnumerable<Guid> tenantIds)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.UniqueName, user.Username),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
        };
        claims.AddRange(tenantIds.Select(t => new Claim("tenant_id", t.ToString())));
        claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));
        claims.AddRange(permissions.Select(p => new Claim("permission", p)));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(
            configuration["Jwt:Key"] ?? "dev-only-key-change-in-production-0123456789abcdef"));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: configuration["Jwt:Issuer"] ?? "erp.identity",
            audience: configuration["Jwt:Audience"] ?? "erp",
            claims: claims,
            expires: DateTime.UtcNow.AddHours(8),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    /// <summary>Genera un refresh token seguro (64 bytes aleatorios en base64url).</summary>
    public RefreshToken CreateRefreshToken(Guid userId)
        => new()
        {
            UserId = userId,
            Token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64))
                .Replace('+', '-').Replace('/', '_'),
            ExpiresAtUtc = DateTime.UtcNow.AddDays(30)
        };
}
