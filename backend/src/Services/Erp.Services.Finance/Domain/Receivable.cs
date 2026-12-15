using Erp.SharedKernel.Domain;

namespace Erp.Services.Finance.Domain;

/// <summary>Cuenta por cobrar (CxC).</summary>
public class Receivable : TenantEntity
{
    public string Description { get; set; } = string.Empty;
    public Guid? CustomerId { get; set; }
    public string? CustomerName { get; set; }
    public decimal Amount { get; set; }
    public decimal PaidAmount { get; private set; }
    public string Currency { get; set; } = "PEN";
    public DateTime DueDate { get; set; }
    public string Status { get; private set; } = "Pending"; // Pending, Partial, Paid
    public string? SourceEvent { get; set; }

    public decimal PendingAmount => Amount - PaidAmount;

    /// <summary>Aplica un cobro parcial/total a la CxC.</summary>
    public void ApplyPayment(decimal amount)
    {
        PaidAmount = Math.Min(Amount, PaidAmount + amount);
        Status = PaidAmount >= Amount ? "Paid" : "Partial";
    }

    /// <summary>Aplica una nota de crédito: reduce el importe original.</summary>
    public void ApplyCredit(decimal amount)
    {
        Amount = Math.Max(0, Amount - amount);
        if (PaidAmount > Amount) PaidAmount = Amount;
        Status = Amount == 0 || PaidAmount >= Amount ? "Paid" : PaidAmount > 0 ? "Partial" : "Pending";
    }
}

/// <summary>Cuenta por pagar (CxP).</summary>
public class Payable : TenantEntity
{
    public string Description { get; set; } = string.Empty;
    public string? SupplierName { get; set; }
    public decimal Amount { get; set; }
    public decimal PaidAmount { get; set; }
    public string Currency { get; set; } = "PEN";
    public DateTime DueDate { get; set; }
    public string Status { get; set; } = "Pending"; // Pending, Partial, Paid
    public string? SourceEvent { get; set; }

    /// <summary>Detracción (SPOT Perú): % del total a depositar en la cuenta del proveedor en el Banco de la Nación.</summary>
    public decimal DetractionRate { get; set; }
    public string? DetractionConstancia { get; set; } // número de constancia de depósito
    public decimal DetractionAmount => Math.Round(Amount * DetractionRate / 100m, 2);
    /// <summary>Monto que efectivamente se paga al proveedor (descontando la detracción).</summary>
    public decimal NetPayableAmount => Amount - DetractionAmount;
}
