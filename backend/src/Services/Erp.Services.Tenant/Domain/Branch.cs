using Erp.SharedKernel.Domain;

namespace Erp.Services.Tenant.Domain;

public class Branch : TenantEntity
{
    public Guid CompanyId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}
