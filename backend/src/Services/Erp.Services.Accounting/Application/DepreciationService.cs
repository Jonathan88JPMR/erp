using Erp.Infrastructure.Persistence;
using Erp.Services.Accounting.Domain;
using Erp.Services.Accounting.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Accounting.Application;

/// <summary>
/// Corre la depreciación lineal del período (yyyy-MM): un asiento por activo
/// (Debe gasto / Haber depreciación acumulada), idempotente por
/// SourceEvent "Depreciation:{assetId}:{period}". Usado por el endpoint
/// manual y por el job mensual (todos los tenants).
/// </summary>
public class DepreciationService(
    AccountingDbContext db, IConfiguration configuration, ISequenceGenerator sequences)
{
    public async Task<List<object>> RunForTenantAsync(Guid tenantId, string period, CancellationToken ct)
    {
        var expenseAccount = configuration["Accounting:DepreciationExpenseAccount"] ?? "68";
        var accumAccount = configuration["Accounting:AccumulatedDepreciationAccount"] ?? "39";

        var assets = await db.FixedAssets.IgnoreQueryFilters()
            .Where(a => a.TenantId == tenantId && a.Status == "Active").ToListAsync(ct);
        var generated = new List<object>();

        foreach (var asset in assets)
        {
            var sourceKey = $"Depreciation:{asset.Id}:{period}";
            if (await db.JournalEntries.IgnoreQueryFilters().AnyAsync(e => e.SourceEvent == sourceKey, ct))
                continue;

            var amount = asset.Depreciate();
            if (amount <= 0) continue;

            var entry = new JournalEntry
            {
                TenantId = tenantId,
                Number = await sequences.NextForTenantAsync(tenantId, "JournalEntry", "JE", 6, ct),
                Description = $"Depreciación {period} - {asset.Code} {asset.Name}",
                SourceEvent = sourceKey,
                Lines =
                [
                    new JournalLine { AccountCode = expenseAccount, AccountName = "Depreciación", Debit = amount, TenantId = tenantId },
                    new JournalLine { AccountCode = accumAccount, AccountName = "Depreciación Acumulada", Credit = amount, TenantId = tenantId }
                ]
            };
            entry.Post();
            db.JournalEntries.Add(entry);
            generated.Add(new { asset.Code, amount, status = asset.Status });
        }

        await db.SaveChangesAsync(ct);
        return generated;
    }

    /// <summary>Todos los tenants (job programado).</summary>
    public async Task<int> RunForAllTenantsAsync(string period, CancellationToken ct)
    {
        var tenantIds = await db.FixedAssets.IgnoreQueryFilters()
            .Where(a => a.Status == "Active").Select(a => a.TenantId).Distinct().ToListAsync(ct);
        var total = 0;
        foreach (var tenantId in tenantIds)
            total += (await RunForTenantAsync(tenantId, period, ct)).Count;
        return total;
    }
}
