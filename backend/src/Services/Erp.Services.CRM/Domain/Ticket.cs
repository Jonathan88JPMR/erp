using Erp.SharedKernel.Domain;

namespace Erp.Services.CRM.Domain;

/// <summary>Ticket de soporte / postventa asociado a un cliente.</summary>
public class Ticket : TenantEntity
{
    public string Number { get; set; } = string.Empty; // TCK-000001
    public string Subject { get; set; } = string.Empty;
    public string? Description { get; set; }
    public Guid? CustomerId { get; set; }
    public string? CustomerName { get; set; }
    public string Priority { get; set; } = "Media"; // Baja, Media, Alta
    public string Status { get; set; } = "Open"; // Open, InProgress, Resolved, Closed
    public string? AssignedTo { get; set; }
    public string? Resolution { get; set; }

    public void StartProgress() => Status = "InProgress";
    public void Assign(string? agent)
    {
        AssignedTo = agent;
        if (Status == "Open") Status = "InProgress";
    }
    public void Resolve(string? resolution)
    {
        Status = "Resolved";
        Resolution = resolution;
    }
    public void Close() => Status = "Closed";
}
