using Erp.SharedKernel.Domain;

namespace Erp.Services.Logistics.Domain;

/// <summary>Toma de inventario físico: compara stock del sistema vs. conteo real y genera ajustes.</summary>
public class PhysicalCount : TenantEntity
{
    public string Number { get; set; } = string.Empty; // CI-000001
    public Guid WarehouseId { get; set; }
    public Warehouse? Warehouse { get; set; }
    public string Status { get; set; } = "Open"; // Open, Applied, Cancelled
    public string? Notes { get; set; }
    public List<PhysicalCountLine> Lines { get; set; } = new();

    public void Apply() => Status = "Applied";
    public void Cancel() => Status = "Cancelled";
}

public class PhysicalCountLine : TenantEntity
{
    public Guid PhysicalCountId { get; set; }
    public Guid ProductId { get; set; }
    public Product? Product { get; set; }
    public decimal SystemQuantity { get; set; }
    public decimal CountedQuantity { get; set; }
    public decimal Difference => CountedQuantity - SystemQuantity;
}
