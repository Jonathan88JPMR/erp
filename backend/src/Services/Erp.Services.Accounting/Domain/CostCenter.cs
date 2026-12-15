using Erp.SharedKernel.Domain;

namespace Erp.Services.Accounting.Domain;

/// <summary>Centro de costo: dimensión analítica opcional de las líneas de asiento.</summary>
public class CostCenter : TenantEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public Guid? ParentId { get; set; }
    public bool IsActive { get; set; } = true;
}
