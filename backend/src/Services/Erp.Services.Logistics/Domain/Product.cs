using Erp.SharedKernel.Domain;

namespace Erp.Services.Logistics.Domain;

public class Product : TenantEntity
{
    public string Sku { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public string UnitOfMeasure { get; set; } = "UND";
    public bool IsStockable { get; set; } = true;
}
