using Erp.SharedKernel.Domain;

namespace Erp.Services.Systems.Domain;

/// <summary>Registro central de auditoría. No se auto-audita (ISkipAudit).</summary>
public class AuditLog : TenantEntity, ISkipAudit
{
    public string Action { get; set; } = string.Empty; // Added, Modified, Deleted
    public string EntityName { get; set; } = string.Empty;
    public string? EntityId { get; set; }
    public string? ChangedBy { get; set; }
    public string Payload { get; set; } = string.Empty;
    public DateTime OccurredOnUtc { get; set; } = DateTime.UtcNow;
    public Guid? EventId { get; set; } // idempotencia
}

/// <summary>Notificación in-app para usuarios.</summary>
public class Notification : TenantEntity
{
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Type { get; set; } = "Info"; // Info, Warning, Success, Error
    public string? TargetUserId { get; set; } // null = broadcast
    public bool IsRead { get; set; }
}
