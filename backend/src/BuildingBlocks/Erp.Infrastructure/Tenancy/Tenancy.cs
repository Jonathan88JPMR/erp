using Microsoft.AspNetCore.Http;

namespace Erp.Infrastructure.Tenancy;

/// <summary>Contexto de empresa (tenant) del request actual.</summary>
public interface ITenantContext
{
    Guid TenantId { get; }
    bool HasTenant { get; }
    void SetTenant(Guid tenantId);
}

public sealed class TenantContext : ITenantContext
{
    public Guid TenantId { get; private set; }
    public bool HasTenant => TenantId != Guid.Empty;
    public void SetTenant(Guid tenantId) => TenantId = tenantId;
}

public interface ICurrentUser
{
    string? UserId { get; }
    string? UserName { get; }
    void SetUser(string? userId, string? userName);
}

public sealed class CurrentUser : ICurrentUser
{
    public string? UserId { get; private set; }
    public string? UserName { get; private set; }
    public void SetUser(string? userId, string? userName)
    {
        UserId = userId;
        UserName = userName;
    }
}

/// <summary>
/// Resuelve el tenant desde el claim "tenant_id" del JWT o el header "X-Tenant-Id".
/// </summary>
public sealed class TenantMiddleware
{
    public const string TenantHeader = "X-Tenant-Id";
    private readonly RequestDelegate _next;

    public TenantMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context, ITenantContext tenant, ICurrentUser currentUser)
    {
        // El header explícito (selector de empresa del frontend) prevalece sobre el claim del JWT.
        var header = context.Request.Headers[TenantHeader].FirstOrDefault();
        var claim = context.User?.FindFirst("tenant_id")?.Value;
        var sub = context.User?.FindFirst("sub")?.Value ?? context.User?.Identity?.Name;
        var name = context.User?.Identity?.Name;

        if (Guid.TryParse(header ?? claim, out var tenantId))
            tenant.SetTenant(tenantId);
        currentUser.SetUser(sub, name);

        await _next(context);
    }
}
