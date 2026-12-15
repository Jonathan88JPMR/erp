using System.Security.Claims;
using Erp.Infrastructure.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Xunit;

namespace Erp.Tests;

public class PermissionTests
{
    private static AuthorizationFilterContext Context(params string[] permissions)
    {
        var http = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                permissions.Select(p => new Claim("permission", p)), "test"))
        };
        return new AuthorizationFilterContext(
            new ActionContext(http, new RouteData(), new ActionDescriptor()),
            []);
    }

    private static async Task<bool> IsAllowed(string required, params string[] claims)
    {
        var ctx = Context(claims);
        await new RequirePermissionAttribute(required).OnAuthorizationAsync(ctx);
        return ctx.Result is null;
    }

    [Fact]
    public async Task Admin_con_asterisco_puede_todo()
    {
        Assert.True(await IsAllowed("accounting.journal.post", "*"));
        Assert.True(await IsAllowed("sales.invoices.issue", "*"));
    }

    [Fact]
    public async Task Permiso_exacto_permite()
    {
        Assert.True(await IsAllowed("sales.invoices.issue", "sales.invoices.issue"));
    }

    [Fact]
    public async Task Comodin_de_modulo_cubre_acciones()
    {
        Assert.True(await IsAllowed("sales.invoices.issue", "sales.*"));
        Assert.True(await IsAllowed("sales.quotes.accept", "sales.*"));
    }

    [Fact]
    public async Task Permiso_de_otro_modulo_deniega()
    {
        Assert.False(await IsAllowed("accounting.journal.post", "sales.*"));
        Assert.False(await IsAllowed("sales.invoices.issue", "crm.*"));
    }

    [Fact]
    public async Task Sin_claims_deniega()
    {
        Assert.False(await IsAllowed("sales.invoices.issue"));
    }

    [Fact]
    public async Task Vendedor_no_puede_contabilizar_ni_aprobar()
    {
        // Rol Vendedor seed: sales.* + crm.*
        Assert.False(await IsAllowed("accounting.journal.post", "sales.*", "crm.*"));
        Assert.False(await IsAllowed("systems.approvals.decide", "sales.*", "crm.*"));
        Assert.True(await IsAllowed("sales.invoices.issue", "sales.*", "crm.*"));
    }
}
