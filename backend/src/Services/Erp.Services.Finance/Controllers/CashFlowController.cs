using Erp.Services.Finance.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Finance.Controllers;

/// <summary>Flujo de caja proyectado: ingresos (CxC) vs. egresos (CxP) por semana.</summary>
[ApiController]
[Route("api/[controller]")]
public class CashFlowController : ControllerBase
{
    private readonly FinanceDbContext _db;

    public CashFlowController(FinanceDbContext db) => _db = db;

    public record WeekBucket(DateTime WeekStart, decimal Inflow, decimal Outflow, decimal Net);

    [HttpGet("projection")]
    public async Task<IActionResult> Projection(CancellationToken ct, [FromQuery] int weeks = 8)
    {
        weeks = Math.Clamp(weeks, 1, 26);
        var today = DateTime.UtcNow.Date;
        var weekStart = today.AddDays(-(int)today.DayOfWeek + 1); // lunes

        var receivables = await _db.Receivables.Where(r => r.Status != "Paid").ToListAsync(ct);
        var payables = await _db.Payables.Where(p => p.Status != "Paid").ToListAsync(ct);

        var buckets = new List<WeekBucket>();
        for (var w = 0; w < weeks; w++)
        {
            var start = weekStart.AddDays(w * 7);
            var end = start.AddDays(7);
            var inflow = receivables
                .Where(r => r.DueDate.Date >= start && r.DueDate.Date < end)
                .Sum(r => r.Amount - r.PaidAmount);
            var outflow = payables
                .Where(p => p.DueDate.Date >= start && p.DueDate.Date < end)
                .Sum(p => p.Amount - p.PaidAmount);
            buckets.Add(new WeekBucket(start, inflow, outflow, inflow - outflow));
        }
        // Pendientes ya vencidos van al primer bucket
        var overdueIn = receivables.Where(r => r.DueDate.Date < weekStart).Sum(r => r.Amount - r.PaidAmount);
        var overdueOut = payables.Where(p => p.DueDate.Date < weekStart).Sum(p => p.Amount - p.PaidAmount);
        if (overdueIn > 0 || overdueOut > 0)
        {
            var b = buckets[0];
            buckets[0] = b with { Inflow = b.Inflow + overdueIn, Outflow = b.Outflow + overdueOut,
                Net = b.Net + overdueIn - overdueOut };
        }
        return Ok(new { from = weekStart, weeks, buckets, overdueIn, overdueOut });
    }
}
