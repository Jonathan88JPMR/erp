using Erp.Infrastructure.Security;
using Erp.Services.Logistics.Domain;
using Erp.Services.Logistics.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Logistics.Controllers;

[ApiController]
[Route("api/[controller]")]
public class QualityController : ControllerBase
{
    private readonly LogisticsDbContext _db;

    public QualityController(LogisticsDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? result, CancellationToken ct)
    {
        var q = _db.QualityChecks.Include(c => c.Product).AsQueryable();
        if (!string.IsNullOrEmpty(result)) q = q.Where(c => c.Result == result);
        return Ok(await q.OrderByDescending(c => c.CreatedAtUtc).Take(200).ToListAsync(ct));
    }

    public record CreateRequest(Guid ProductId, string Type, string? Reference,
        decimal Quantity, string? Inspector, string? Notes);

    [HttpPost]
    [RequirePermission("logistics.purchases.create")]
    public async Task<IActionResult> Create([FromBody] CreateRequest r, CancellationToken ct)
    {
        var count = await _db.QualityChecks.CountAsync(ct);
        var check = new QualityCheck
        {
            Number = $"QC-{(count + 1):D6}",
            ProductId = r.ProductId,
            Type = r.Type == "Produccion" ? "Produccion" : "Recepcion",
            Reference = r.Reference,
            Quantity = r.Quantity,
            Inspector = r.Inspector,
            Notes = r.Notes
        };
        _db.QualityChecks.Add(check);
        await _db.SaveChangesAsync(ct);
        return Ok(check);
    }

    public record ResultRequest(string? Notes);

    [HttpPost("{id:guid}/pass")]
    [RequirePermission("logistics.purchases.create")]
    public async Task<IActionResult> Pass(Guid id, [FromBody] ResultRequest r, CancellationToken ct)
        => await Transition(id, c => c.SetResult("Passed", r.Notes), ct);

    [HttpPost("{id:guid}/fail")]
    [RequirePermission("logistics.purchases.create")]
    public async Task<IActionResult> Fail(Guid id, [FromBody] ResultRequest r, CancellationToken ct)
        => await Transition(id, c => c.SetResult("Failed", r.Notes), ct);

    private async Task<IActionResult> Transition(Guid id, Action<QualityCheck> action, CancellationToken ct)
    {
        var c = await _db.QualityChecks.FindAsync([id], ct);
        if (c is null) return NotFound();
        action(c);
        await _db.SaveChangesAsync(ct);
        return Ok(c);
    }
}
