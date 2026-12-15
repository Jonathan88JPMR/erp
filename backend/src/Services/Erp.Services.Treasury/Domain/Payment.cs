using Erp.SharedKernel.Contracts;
using Erp.SharedKernel.Domain;

namespace Erp.Services.Treasury.Domain;

/// <summary>Cobro registrado en tesorería. Al crearlo publica PaymentReceived.</summary>
public class Payment : TenantEntity
{
    public string Reference { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "PEN";
    public string Method { get; set; } = string.Empty; // Efectivo, Transferencia, Cheque, Tarjeta
    public string? CustomerName { get; set; }
    public DateTime PaymentDate { get; set; } = DateTime.UtcNow;
    public string Status { get; set; } = "Confirmed"; // Confirmed, Cancelled

    public static Payment Create(string reference, decimal amount, string currency,
        string method, string? customerName, Guid tenantId)
    {
        var payment = new Payment
        {
            Reference = reference,
            Amount = amount,
            Currency = currency,
            Method = method,
            CustomerName = customerName,
            TenantId = tenantId
        };

        payment.Raise(new PaymentReceived
        {
            PaymentId = payment.Id,
            Reference = reference,
            Amount = amount,
            Currency = currency,
            Method = method,
            CustomerName = customerName,
            TenantId = tenantId
        });

        return payment;
    }
}
