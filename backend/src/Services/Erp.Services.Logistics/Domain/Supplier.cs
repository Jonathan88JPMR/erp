using Erp.SharedKernel.Domain;

namespace Erp.Services.Logistics.Domain;

public class Supplier : TenantEntity
{
    public string Name { get; set; } = string.Empty;
    public string TaxId { get; set; } = string.Empty;
    public string? ContactName { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public string Currency { get; set; } = "PEN";
    public bool IsActive { get; set; } = true;
}
