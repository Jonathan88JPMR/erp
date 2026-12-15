using Erp.Infrastructure.Security;
using Erp.Infrastructure.Tenancy;
using Erp.Services.Logistics.Application;
using Erp.Services.Logistics.Domain;
using Erp.Services.Logistics.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Logistics.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PhysicalCountsController : ControllerBase
{
    private readonly LogisticsDbContext _db;
    private readonly CostingService _costing;
    private readonly ITenantContext _tenant;

    public PhysicalCountsController(LogisticsDbContext db, CostingService costing, ITenantContext tenant)
    {
        _db = db;
        _costing = costing;
        _tenant = tenant;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
        => Ok(await _db.PhysicalCounts.Include(c => c.Warehouse).Include(c => c.Lines)
            .ThenInclude(l => l.Product).OrderByDescending(c => c.CreatedAtUtc).Take(100).ToListAsync(ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
        => await _db.PhysicalCounts.Include(c => c.Warehouse).Include(c => c.Lines)
            .ThenInclude(l => l.Product).FirstOrDefaultAsync(c => c.Id == id, ct) is { } c ? Ok(c) : NotFound();

    public record CreateRequest(Guid WarehouseId, string? Notes);
    public record CountLineRequest(Guid ProductId, decimal CountedQuantity);
    public record UpdateLinesRequest(List<CountLineRequest> Lines);

    /// <summary>Crea un conteo con snapshot del stock actual del almacén.</summary>
    [HttpPost]
    [RequirePermission("logistics.stock.adjust")]
    public async Task<IActionResult> Create([FromBody] CreateRequest request, CancellationToken ct)
    {
        var stocks = await _db.StockItems.Where(s => s.WarehouseId == request.WarehouseId).ToListAsync(ct);
        var count = await _db.PhysicalCounts.CountAsync(ct);
        var pc = new PhysicalCount
        {
            Number = $"CI-{(count + 1):D6}",
            WarehouseId = request.WarehouseId,
            Notes = request.Notes,
            Lines = stocks.Select(s => new PhysicalCountLine
            {
                ProductId = s.ProductId,
                SystemQuantity = s.Quantity,
                CountedQuantity = s.Quantity
            }).ToList()
        };
        _db.PhysicalCounts.Add(pc);
        await _db.SaveChangesAsync(ct);
        return Ok(pc);
    }

    /// <summary>Actualiza las cantidades contadas.</summary>
    [HttpPut("{id:guid}/lines")]
    [RequirePermission("logistics.stock.adjust")]
    public async Task<IActionResult> UpdateLines(Guid id, [FromBody] UpdateLinesRequest request, CancellationToken ct)
    {
        var pc = await _db.PhysicalCounts.Include(c => c.Lines).FirstOrDefaultAsync(c => c.Id == id, ct);
        if (pc is null) return NotFound();
        if (pc.Status != "Open") return BadRequest(new { error = "El conteo no está abierto." });

        foreach (var l in request.Lines)
        {
            var line = pc.Lines.FirstOrDefault(x => x.ProductId == l.ProductId);
            if (line is not null) line.CountedQuantity = l.CountedQuantity;
            else pc.Lines.Add(new PhysicalCountLine { ProductId = l.ProductId, SystemQuantity = 0, CountedQuantity = l.CountedQuantity });
        }
        await _db.SaveChangesAsync(ct);
        return Ok(pc);
    }

    /// <summary>Aplica el conteo: genera ajustes de entrada/salida por cada diferencia.</summary>
    [HttpPost("{id:guid}/apply")]
    [RequirePermission("logistics.stock.adjust")]
    public async Task<IActionResult> Apply(Guid id, CancellationToken ct)
    {
        var pc = await _db.PhysicalCounts.Include(c => c.Lines).FirstOrDefaultAsync(c => c.Id == id, ct);
        if (pc is null) return NotFound();
        if (pc.Status != "Open") return BadRequest(new { error = "El conteo no está abierto." });

        try
        {
            foreach (var line in pc.Lines.Where(l => l.Difference != 0))
            {
                if (line.Difference > 0)
                    await _costing.AddStockAsync(line.ProductId, pc.WarehouseId, line.Difference, null, pc.Number, _tenant.TenantId, ct);
                else
                    await _costing.RemoveStockAsync(line.ProductId, pc.WarehouseId, -line.Difference, pc.Number, _tenant.TenantId, ct);
            }
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }

        pc.Apply();
        await _db.SaveChangesAsync(ct);
        return Ok(pc);
    }

    [HttpPost("{id:guid}/cancel")]
    [RequirePermission("logistics.stock.adjust")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct)
    {
        var pc = await _db.PhysicalCounts.FindAsync([id], ct);
        if (pc is null) return NotFound();
        if (pc.Status != "Open") return BadRequest(new { error = "El conteo no está abierto." });
        pc.Cancel();
        await _db.SaveChangesAsync(ct);
        return Ok(pc);
    }
}
