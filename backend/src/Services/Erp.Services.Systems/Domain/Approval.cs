using Erp.SharedKernel.Domain;

namespace Erp.Services.Systems.Domain;

/// <summary>Regla de aprobación por empresa: qué entidad y desde qué monto exige aprobación.</summary>
public class ApprovalRule : TenantEntity
{
    /// <summary>Tipo de entidad: "PurchaseOrder", "CreditNote"…</summary>
    public string EntityType { get; set; } = string.Empty;
    /// <summary>Monto mínimo que dispara la aprobación (por debajo se auto-aprueba).</summary>
    public decimal MinAmount { get; set; }
    /// <summary>Rol aprobador (informativo; cualquier usuario con permiso systems.approvals.decide decide).</summary>
    public string ApproverRole { get; set; } = "Administrador";
    public bool IsActive { get; set; } = true;
}

/// <summary>Solicitud de aprobación generada por un servicio vía ApprovalRequested.</summary>
public class ApprovalRequest : TenantEntity
{
    public string SourceService { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public Guid EntityId { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "PEN";
    public string? Description { get; set; }
    public string? RequestedBy { get; set; }
    public string Status { get; set; } = "Pending"; // Pending, Approved, AutoApproved, Rejected
    public string? DecidedBy { get; set; }
    public DateTime? DecidedAtUtc { get; set; }
    public string? Comment { get; set; }
}
