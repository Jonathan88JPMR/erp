using Erp.SharedKernel.Domain;

namespace Erp.Services.Finance.Domain;

/// <summary>Imputación de un cobro de Tesorería a una CxC específica.</summary>
public class PaymentAllocation : TenantEntity
{
    public Guid PaymentId { get; set; }
    public Guid ReceivableId { get; set; }
    public decimal Amount { get; set; }
    public DateTime AllocatedAtUtc { get; set; } = DateTime.UtcNow;
}
