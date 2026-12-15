using Erp.SharedKernel.Domain;

namespace Erp.Services.HR.Domain;

/// <summary>Plaza abierta de reclutamiento.</summary>
public class JobOpening : TenantEntity
{
    public string Title { get; set; } = string.Empty;
    public string? Department { get; set; }
    public int Positions { get; set; } = 1;
    public decimal? Salary { get; set; }
    public string Status { get; set; } = "Open"; // Open, OnHold, Closed
    public string? Description { get; set; }
}

/// <summary>Candidato en proceso de selección con etapa tipo kanban.</summary>
public class Candidate : TenantEntity
{
    public Guid JobOpeningId { get; set; }
    public JobOpening? JobOpening { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string Stage { get; set; } = "Applied"; // Applied, Screening, Interview, Offer, Hired, Rejected
    public string? Notes { get; set; }

    public void MoveTo(string stage) => Stage = stage;
}
