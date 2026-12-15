using Erp.SharedKernel.Domain;

namespace Erp.Services.CRM.Domain;

/// <summary>Actividad de seguimiento comercial: tarea, llamada, reunión o email programado.</summary>
public class Activity : TenantEntity
{
    public string Type { get; set; } = "Tarea"; // Tarea, Llamada, Reunion, Email
    public string Subject { get; set; } = string.Empty;
    public string? Description { get; set; }
    public Guid? CustomerId { get; set; }
    public string? CustomerName { get; set; }
    public Guid? OpportunityId { get; set; }
    public DateTime? DueAtUtc { get; set; }
    public string? AssignedTo { get; set; }
    public bool IsDone { get; set; }
    public DateTime? DoneAtUtc { get; set; }

    public void Complete()
    {
        IsDone = true;
        DoneAtUtc = DateTime.UtcNow;
    }
}
