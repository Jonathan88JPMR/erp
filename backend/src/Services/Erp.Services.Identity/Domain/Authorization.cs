using Erp.SharedKernel.Domain;

namespace Erp.Services.Identity.Domain;

public class Role : TenantEntity
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

/// <summary>Permiso asignado a un rol (código: "modulo.entidad.accion").</summary>
public class RolePermission : TenantEntity
{
    public Guid RoleId { get; set; }
    public string Code { get; set; } = string.Empty;
}

public class UserRole : TenantEntity
{
    public Guid UserId { get; set; }
    public Guid RoleId { get; set; }
}

/// <summary>Empresas a las que un usuario tiene acceso. No se filtra por tenant.</summary>
public class UserTenantAccess : AuditableEntity
{
    public Guid UserId { get; set; }
    public Guid TenantId { get; set; }
}

/// <summary>Refresh token rotatorio para renovar el JWT sin re-login.</summary>
public class RefreshToken : AuditableEntity
{
    public Guid UserId { get; set; }
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? RevokedAtUtc { get; set; }
    public string? ReplacedByToken { get; set; }

    public bool IsActive => RevokedAtUtc is null && ExpiresAtUtc > DateTime.UtcNow;
}
