using Erp.SharedKernel.Domain;

namespace Erp.Services.HR.Domain;

/// <summary>Evaluación de desempeño por período con puntaje 0-100.</summary>
public class PerformanceReview : TenantEntity
{
    public Guid EmployeeId { get; set; }
    public Employee? Employee { get; set; }
    public string Period { get; set; } = string.Empty; // 2025-S1, 2025-Q4
    public int Score { get; set; } // 0-100
    public string? Goals { get; set; }
    public string? Comments { get; set; }
    public string Reviewer { get; set; } = string.Empty;
    public string Status { get; set; } = "Draft"; // Draft, Approved

    public string Rating => Score switch
    {
        >= 90 => "Excelente",
        >= 75 => "Bueno",
        >= 60 => "Regular",
        _ => "Deficiente"
    };

    public void Approve() => Status = "Approved";
}
