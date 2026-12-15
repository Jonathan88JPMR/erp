using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Erp.Infrastructure.Security;

/// <summary>
/// Exige un permiso granular del JWT (claim "permission"), con soporte de
/// comodines: la claim "*" permite todo y "modulo.*" cubre "modulo.entidad.accion".
/// También un permiso requerido "modulo.*" lo satisface una claim más específica
/// del mismo módulo. Uso: [RequirePermission("sales.invoices.issue")].
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class RequirePermissionAttribute(string permission) : Attribute, IAsyncAuthorizationFilter
{
    public Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var claims = context.HttpContext.User
            .FindAll("permission")
            .Select(c => c.Value)
            .ToList();

        if (claims.Contains("*") || claims.Any(c => Matches(c, permission)))
            return Task.CompletedTask;

        context.Result = new ForbidResult();
        return Task.CompletedTask;
    }

    private static bool Matches(string claim, string required)
    {
        if (string.Equals(claim, required, StringComparison.OrdinalIgnoreCase))
            return true;

        // "sales.*" cubre "sales.invoices.issue"
        if (claim.EndsWith(".*") && required.StartsWith(claim[..^1], StringComparison.OrdinalIgnoreCase))
            return true;

        // requerir "sales.*" lo satisface "sales.invoices.issue"
        if (required.EndsWith(".*") && claim.StartsWith(required[..^1], StringComparison.OrdinalIgnoreCase))
            return true;

        return false;
    }
}
