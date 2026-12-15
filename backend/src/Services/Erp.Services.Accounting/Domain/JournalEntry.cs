using Erp.SharedKernel.Contracts;
using Erp.SharedKernel.Domain;

namespace Erp.Services.Accounting.Domain;

/// <summary>Asiento contable (doble partida). Draft → Posted.</summary>
public class JournalEntry : TenantEntity
{
    public string Number { get; set; } = string.Empty;
    public DateTime EntryDate { get; set; } = DateTime.UtcNow;
    public string Description { get; set; } = string.Empty;
    public string Status { get; private set; } = "Draft"; // Draft, Posted
    public string? SourceEvent { get; set; } // p.ej. "PaymentReceived" para asientos automáticos
    /// <summary>Sucursal (maestro en servicio Tenant, referencia sin FK cross-service).</summary>
    public Guid? BranchId { get; set; }

    public List<JournalLine> Lines { get; set; } = [];

    public decimal TotalDebit => Lines.Sum(l => l.Debit);
    public decimal TotalCredit => Lines.Sum(l => l.Credit);
    public bool IsBalanced => TotalDebit == TotalCredit && TotalDebit > 0;

    /// <summary>Contabiliza el asiento (inmutable desde entonces) y publica JournalEntryPosted.</summary>
    public Result Post()
    {
        if (Status == "Posted")
            return Result.Failure(new Error("JournalEntry.AlreadyPosted", "El asiento ya está contabilizado."));
        if (!IsBalanced)
            return Result.Failure(new Error("JournalEntry.Unbalanced",
                $"El asiento no cuadra: Debe {TotalDebit} ≠ Haber {TotalCredit}."));

        Status = "Posted";
        Raise(new JournalEntryPosted
        {
            JournalEntryId = Id,
            Number = Number,
            TotalDebit = TotalDebit,
            TotalCredit = TotalCredit,
            Description = Description,
            TenantId = TenantId
        });
        return Result.Success();
    }
}

public class JournalLine : TenantEntity
{
    public Guid JournalEntryId { get; set; }
    public JournalEntry? JournalEntry { get; set; }
    public string AccountCode { get; set; } = string.Empty;
    public string? AccountName { get; set; }
    public decimal Debit { get; set; }
    public decimal Credit { get; set; }
    public string? Description { get; set; }
    /// <summary>Dimensión analítica opcional (centro de costo).</summary>
    public Guid? CostCenterId { get; set; }
}
