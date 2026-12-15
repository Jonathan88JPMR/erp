using Erp.SharedKernel.Domain;

namespace Erp.Services.Accounting.Domain;

/// <summary>
/// Período contable "yyyy-MM". Al cerrarse bloquea la creación y
/// contabilización de asientos con fecha dentro del período.
/// </summary>
public class AccountingPeriod : TenantEntity
{
    /// <summary>Período en formato "yyyy-MM" (p.ej. "2026-12").</summary>
    public string Period { get; set; } = string.Empty;
    public string Status { get; private set; } = "Open"; // Open, Closed
    public DateTime? ClosedAtUtc { get; private set; }
    public string? ClosedBy { get; private set; }

    public static string Of(DateTime date) => date.ToString("yyyy-MM");

    public Result Close(string? closedBy)
    {
        if (Status == "Closed")
            return Result.Failure(new Error("Period.Closed", $"El período {Period} ya está cerrado."));
        Status = "Closed";
        ClosedAtUtc = DateTime.UtcNow;
        ClosedBy = closedBy;
        return Result.Success();
    }

    public Result Reopen()
    {
        if (Status == "Open")
            return Result.Failure(new Error("Period.Open", $"El período {Period} ya está abierto."));
        Status = "Open";
        ClosedAtUtc = null;
        ClosedBy = null;
        return Result.Success();
    }
}
