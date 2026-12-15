using Erp.SharedKernel.Domain;

namespace Erp.Services.CRM.Domain;

public class Customer : TenantEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? DocumentId { get; set; }
    public string Stage { get; set; } = "Lead"; // Lead, Prospect, Client
}
