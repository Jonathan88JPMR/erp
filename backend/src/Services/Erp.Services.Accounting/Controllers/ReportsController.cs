using Erp.Services.Accounting.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Accounting.Controllers;

[ApiController]
[Route("api/reports")]
public class ReportsController : ControllerBase
{
    private readonly AccountingDbContext _db;

    public ReportsController(AccountingDbContext db) => _db = db;

    /// <summary>Balance de comprobación: sumas Debe/Haber por cuenta de asientos contabilizados.</summary>
    [HttpGet("trial-balance")]
    public async Task<IActionResult> TrialBalance([FromQuery] string? format, CancellationToken ct)
    {
        if (format == "csv")
            return await TrialBalanceCsv(ct);

        var rows = await _db.JournalLines
            .Where(l => l.JournalEntry!.Status == "Posted")
            .GroupBy(l => new { l.AccountCode, l.AccountName })
            .Select(g => new
            {
                g.Key.AccountCode,
                g.Key.AccountName,
                Debit = g.Sum(l => l.Debit),
                Credit = g.Sum(l => l.Credit),
            })
            .OrderBy(r => r.AccountCode)
            .ToListAsync(ct);

        return Ok(new
        {
            rows = rows.Select(r => new
            {
                r.AccountCode,
                r.AccountName,
                r.Debit,
                r.Credit,
                Balance = r.Debit - r.Credit
            }),
            totalDebit = rows.Sum(r => r.Debit),
            totalCredit = rows.Sum(r => r.Credit)
        });
    }

    /// <summary>Exporta el balance de comprobación a CSV.</summary>
    private async Task<IActionResult> TrialBalanceCsv(CancellationToken ct)
    {
        var rows = await _db.JournalLines
            .Where(l => l.JournalEntry!.Status == "Posted")
            .GroupBy(l => new { l.AccountCode, l.AccountName })
            .Select(g => new
            {
                g.Key.AccountCode,
                g.Key.AccountName,
                Debit = g.Sum(l => l.Debit),
                Credit = g.Sum(l => l.Credit)
            })
            .OrderBy(r => r.AccountCode)
            .ToListAsync(ct);

        var csv = new System.Text.StringBuilder("Cuenta,Nombre,Debe,Haber,Saldo\n");
        foreach (var r in rows)
            csv.AppendLine($"{r.AccountCode},{r.AccountName},{r.Debit},{r.Credit},{r.Debit - r.Credit}");
        csv.AppendLine($",TOTALES,{rows.Sum(r => r.Debit)},{rows.Sum(r => r.Credit)},");

        return File(System.Text.Encoding.UTF8.GetBytes(csv.ToString()),
            "text/csv", "balance-comprobacion.csv");
    }

    /// <summary>Libro mayor de una cuenta.</summary>
    [HttpGet("ledger/{accountCode}")]
    public async Task<IActionResult> Ledger(string accountCode, CancellationToken ct)
    {
        var lines = await _db.JournalLines
            .Where(l => l.AccountCode == accountCode && l.JournalEntry!.Status == "Posted")
            .OrderBy(l => l.JournalEntry!.EntryDate)
            .Select(l => new
            {
                l.JournalEntry!.Number,
                l.JournalEntry.EntryDate,
                l.Description,
                l.Debit,
                l.Credit
            })
            .ToListAsync(ct);

        return Ok(new { accountCode, lines });
    }

    /// <summary>Movimiento acumulado por centro de costo (solo asientos contabilizados).</summary>
    [HttpGet("by-cost-center")]
    public async Task<IActionResult> ByCostCenter(CancellationToken ct)
    {
        var rows = await _db.JournalLines
            .Where(l => l.JournalEntry!.Status == "Posted" && l.CostCenterId != null)
            .GroupBy(l => l.CostCenterId)
            .Select(g => new
            {
                CostCenterId = g.Key,
                TotalDebit = g.Sum(l => l.Debit),
                TotalCredit = g.Sum(l => l.Credit),
                Count = g.Count()
            })
            .ToListAsync(ct);

        var ids = rows.Select(r => r.CostCenterId!.Value).ToList();
        var centers = await _db.CostCenters
            .Where(c => ids.Contains(c.Id))
            .ToDictionaryAsync(c => c.Id, ct);

        return Ok(rows.Select(r => new
        {
            r.CostCenterId,
            Code = centers.TryGetValue(r.CostCenterId!.Value, out var c) ? c.Code : "?",
            Name = centers.TryGetValue(r.CostCenterId!.Value, out var cc) ? cc.Name : "?",
            r.TotalDebit,
            r.TotalCredit,
            r.Count
        }));
    }
}
