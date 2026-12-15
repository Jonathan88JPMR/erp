using Erp.Infrastructure.Persistence;
using Erp.Infrastructure.Security;
using Erp.Services.Logistics.Application;
using Erp.Services.Logistics.Domain;
using Erp.Services.Logistics.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Logistics.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TransfersController : ControllerBase
{
    private readonly LogisticsDbContext _db;
    private readonly CostingService _costing;
    private readonly ISequenceGenerator _sequences;

    public TransfersController(LogisticsDbContext db, CostingService costing, ISequenceGenerator sequences)
    {
        _db = db;
        _costing = costing;
        _sequences = sequences;
    }

    public record CreateTransferRequest(Guid FromWarehouseId, Guid ToWarehouseId,
        string? Notes, List<TransferLineRequest> Lines);
    public record TransferLineRequest(Guid ProductId, decimal Quantity);

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? status, CancellationToken ct)
    {
        var query = _db.WarehouseTransfers.Include(t => t.Lines).AsQueryable();
        if (!string.IsNullOrEmpty(status))
            query = query.Where(t => t.Status == status);
        return Ok(await query.OrderByDescending(t => t.CreatedAtUtc).Take(200).ToListAsync(ct));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
        => await _db.WarehouseTransfers.Include(t => t.Lines)
            .FirstOrDefaultAsync(t => t.Id == id, ct) is { } t ? Ok(t) : NotFound();

    /// <summary>Crea una transferencia en borrador (origen ≠ destino).</summary>
    [HttpPost]
    [RequirePermission("logistics.transfers.create")]
    public async Task<IActionResult> Create([FromBody] CreateTransferRequest request, CancellationToken ct)
    {
        if (request.FromWarehouseId == request.ToWarehouseId)
            return BadRequest(new { error = "El almacén origen y destino deben ser distintos." });
        if (request.Lines.Count == 0 || request.Lines.Any(l => l.Quantity <= 0))
            return BadRequest(new { error = "La transferencia requiere líneas con cantidad > 0." });

        var warehouseIds = new[] { request.FromWarehouseId, request.ToWarehouseId };
        if (await _db.Warehouses.CountAsync(w => warehouseIds.Contains(w.Id), ct) != 2)
            return BadRequest(new { error = "Almacén origen o destino no encontrado." });

        var transfer = new WarehouseTransfer
        {
            Number = await _sequences.NextAsync("WarehouseTransfer", "TR", 6, ct),
            FromWarehouseId = request.FromWarehouseId,
            ToWarehouseId = request.ToWarehouseId,
            Notes = request.Notes,
            Lines = request.Lines.Select(l => new WarehouseTransferLine
            {
                ProductId = l.ProductId,
                Quantity = l.Quantity
            }).ToList()
        };
        _db.WarehouseTransfers.Add(transfer);
        await _db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(GetById), new { id = transfer.Id }, transfer);
    }

    /// <summary>Despacha: sale el stock del almacén origen valorizado (PEPS/UEPS/promedio).</summary>
    [HttpPost("{id:guid}/dispatch")]
    [RequirePermission("logistics.transfers.dispatch")]
    public async Task<IActionResult> Dispatch(Guid id, CancellationToken ct)
    {
        var transfer = await _db.WarehouseTransfers.Include(t => t.Lines)
            .FirstOrDefaultAsync(t => t.Id == id, ct);
        if (transfer is null) return NotFound();

        var result = transfer.Dispatch();
        if (result.IsFailure) return BadRequest(new { error = result.Error.Message });

        try
        {
            foreach (var line in transfer.Lines)
            {
                var totalCost = await _costing.RemoveStockAsync(
                    line.ProductId, transfer.FromWarehouseId, line.Quantity,
                    transfer.Number, transfer.TenantId, ct);
                line.UnitCost = line.Quantity > 0 ? totalCost / line.Quantity : 0;
            }
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { error = ex.Message });
        }

        await _db.SaveChangesAsync(ct);
        return Ok(transfer);
    }

    /// <summary>Recepción en destino: ingresa el stock con el costo del despacho.</summary>
    [HttpPost("{id:guid}/receive")]
    [RequirePermission("logistics.transfers.receive")]
    public async Task<IActionResult> Receive(Guid id, CancellationToken ct)
    {
        var transfer = await _db.WarehouseTransfers.Include(t => t.Lines)
            .FirstOrDefaultAsync(t => t.Id == id, ct);
        if (transfer is null) return NotFound();

        var result = transfer.Receive();
        if (result.IsFailure) return BadRequest(new { error = result.Error.Message });

        foreach (var line in transfer.Lines)
            await _costing.AddStockAsync(line.ProductId, transfer.ToWarehouseId,
                line.Quantity, line.UnitCost, transfer.Number, transfer.TenantId, ct);

        await _db.SaveChangesAsync(ct);
        return Ok(transfer);
    }

    /// <summary>Anula una transferencia en borrador.</summary>
    [HttpPost("{id:guid}/cancel")]
    [RequirePermission("logistics.transfers.cancel")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct)
    {
        var transfer = await _db.WarehouseTransfers.FindAsync([id], ct);
        if (transfer is null) return NotFound();

        var result = transfer.Cancel();
        if (result.IsFailure) return BadRequest(new { error = result.Error.Message });

        await _db.SaveChangesAsync(ct);
        return Ok(transfer);
    }
}
