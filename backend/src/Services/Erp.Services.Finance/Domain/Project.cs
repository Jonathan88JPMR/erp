using Erp.SharedKernel.Domain;

namespace Erp.Services.Finance.Domain;

/// <summary>Proyecto con presupuesto y costos imputados (rubros constructor/consultoría/desarrolladora).</summary>
public class Project : TenantEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public Guid? CustomerId { get; set; }
    public string? CustomerName { get; set; }
    public decimal Budget { get; set; }
    public string Currency { get; set; } = "PEN";
    public string Status { get; private set; } = "Active"; // Active, Closed, OnHold
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }

    public List<ProjectCost> Costs { get; set; } = [];

    public decimal TotalCost => Costs.Sum(c => c.Amount);
    public decimal RemainingBudget => Budget - TotalCost;
    public decimal ExecutedPercent => Budget <= 0 ? 0 : TotalCost / Budget * 100m;

    public Result Close()
    {
        if (Status != "Active")
            return Result.Failure(new Error("Project.NotActive", "El proyecto no está activo."));
        Status = "Closed";
        return Result.Success();
    }
}

/// <summary>Costo imputado a un proyecto.</summary>
public class ProjectCost : TenantEntity
{
    public Guid ProjectId { get; set; }
    public Project? Project { get; set; }
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = "General"; // Materiales, ManoObra, Servicios, Otros
    public decimal Amount { get; set; }
    public DateOnly Date { get; set; }
}
