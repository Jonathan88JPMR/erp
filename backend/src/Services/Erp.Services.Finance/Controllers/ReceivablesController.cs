using Erp.Infrastructure.Security;
using Erp.Services.Finance.Domain;
using Erp.Services.Finance.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Finance.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ReceivablesController : ControllerBase
{
    private readonly FinanceDbContext _db;

    public ReceivablesController(FinanceDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? status, CancellationToken ct)
    {
        var query = _db.Receivables.AsQueryable();
        if (!string.IsNullOrEmpty(status))
            query = query.Where(r => r.Status == status);
        return Ok(await query.OrderBy(r => r.DueDate).Take(200).ToListAsync(ct));
    }

    [HttpPost]
    [RequirePermission("finance.receivables.create")]
    public async Task<IActionResult> Create([FromBody] Receivable receivable, CancellationToken ct)
    {
        _db.Receivables.Add(receivable);
        await _db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(GetAll), new { id = receivable.Id }, receivable);
    }

    /// <summary>Cobros de tesorería imputados a una CxC.</summary>
    [HttpGet("{id:guid}/allocations")]
    public async Task<IActionResult> GetAllocations(Guid id, CancellationToken ct)
        => Ok(await _db.PaymentAllocations
            .Where(a => a.ReceivableId == id)
            .OrderByDescending(a => a.AllocatedAtUtc)
            .ToListAsync(ct));

    /// <summary>Antigüedad de saldos: 0-30, 31-60, 61-90 y +90 días vencidos.</summary>
    [HttpGet("aging")]
    public async Task<IActionResult> Aging(CancellationToken ct)
    {
        var today = DateTime.UtcNow.Date;
        var open = await _db.Receivables
            .Where(r => r.Status != "Paid")
            .Select(r => new { r.DueDate, Pending = r.Amount - r.PaidAmount })
            .ToListAsync(ct);

        var buckets = open
            .GroupBy(r => (today - r.DueDate.Date).Days switch
            {
                <= 0 => "Por vencer",
                <= 30 => "1-30",
                <= 60 => "31-60",
                <= 90 => "61-90",
                _ => "+90"
            })
            .ToDictionary(g => g.Key, g => g.Sum(r => r.Pending));

        return Ok(new
        {
            buckets,
            totalPending = open.Sum(r => r.Pending)
        });
    }
}
