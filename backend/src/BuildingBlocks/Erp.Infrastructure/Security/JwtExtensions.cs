using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace Erp.Infrastructure.Security;

public static class JwtExtensions
{
    /// <summary>
    /// Autenticación JWT compartida por todos los servicios.
    /// Config: Jwt:Key, Jwt:Issuer, Jwt:Audience.
    /// </summary>
    public static IServiceCollection AddErpJwtBearer(
        this IServiceCollection services, IConfiguration configuration)
    {
        var key = configuration["Jwt:Key"]
            ?? "dev-only-key-change-in-production-0123456789abcdef";

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = configuration["Jwt:Issuer"] ?? "erp.identity",
                    ValidAudience = configuration["Jwt:Audience"] ?? "erp",
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
                    ClockSkew = TimeSpan.FromMinutes(1)
                };
            });

        services.AddAuthorization();
        return services;
    }
}
