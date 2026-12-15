using Erp.SharedKernel.Domain;

namespace Erp.Services.Finance.Domain;

/// <summary>Presupuesto por centro de costo/período.</summary>
public class Budget : TenantEntity
{
    public string Name { get; set; } = string.Empty;
    public int Year { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal ExecutedAmount { get; set; }
    public string Status { get; set; } = "Draft"; // Draft, Approved, Closed
}
