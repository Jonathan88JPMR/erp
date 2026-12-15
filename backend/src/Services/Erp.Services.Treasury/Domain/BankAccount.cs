using Erp.SharedKernel.Domain;

namespace Erp.Services.Treasury.Domain;

public class BankAccount : TenantEntity
{
    public string BankName { get; set; } = string.Empty;
    public string AccountNumber { get; set; } = string.Empty;
    public string Currency { get; set; } = "PEN";
    public decimal Balance { get; set; }
}
