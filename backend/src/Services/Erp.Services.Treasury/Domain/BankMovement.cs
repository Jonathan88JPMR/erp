using Erp.SharedKernel.Domain;

namespace Erp.Services.Treasury.Domain;

/// <summary>Movimiento de una cuenta bancaria (extracto).</summary>
public class BankMovement : TenantEntity
{
    public Guid BankAccountId { get; set; }
    public BankAccount? BankAccount { get; set; }
    public string Type { get; set; } = "Credit"; // Credit (abono), Debit (cargo)
    public decimal Amount { get; set; }
    public string Reference { get; set; } = string.Empty;
    public DateTime Date { get; set; } = DateTime.UtcNow;
    public bool Reconciled { get; set; }
}
