using Erp.Infrastructure.Security;
using Erp.Services.Logistics.Domain;
using Erp.Services.Logistics.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Logistics.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PurchaseOrdersController : ControllerBase
{
    private readonly LogisticsDbContext _db;
    private readonly Erp.Infrastructure.Tenancy.ICurrentUser _currentUser;

    public PurchaseOrdersController(LogisticsDbContext db, Erp.Infrastructure.Tenancy.ICurrentUser currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public record CreatePORequest(string SupplierName, string? Currency,
        List<POLineRequest> Lines);
    public record POLineRequest(Guid ProductId, decimal Quantity, decimal UnitPrice);
    public record ReceiveRequest(Guid WarehouseId);

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] Guid? branchId, CancellationToken ct)
    {
        var query = _db.PurchaseOrders.Include(p => p.Lines).AsQueryable();
        if (branchId.HasValue)
            query = query.Where(p => p.BranchId == branchId);
        return Ok(await query.OrderByDescending(p => p.OrderDate).Take(100).ToListAsync(ct));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
        => await _db.PurchaseOrders.Include(p => p.Lines)
            .FirstOrDefaultAsync(p => p.Id == id, ct) is { } p ? Ok(p) : NotFound();

    [HttpPost]
    [RequirePermission("logistics.purchases.create")]
    public async Task<IActionResult> Create([FromBody] CreatePORequest request, CancellationToken ct)
    {
        var count = await _db.PurchaseOrders.CountAsync(ct);
        var po = new PurchaseOrder
        {
            Number = $"OC-{(count + 1):D6}",
            SupplierName = request.SupplierName,
            Currency = request.Currency ?? "PEN",
            Lines = request.Lines.Select(l => new PurchaseOrderLine
            {
                ProductId = l.ProductId,
                Quantity = l.Quantity,
                UnitPrice = l.UnitPrice
            }).ToList()
        };
        _db.PurchaseOrders.Add(po);
        await _db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(GetById), new { id = po.Id }, po);
    }

    [HttpPost("{id:guid}/send")]
    [RequirePermission("logistics.purchases.send")]
    public async Task<IActionResult> Send(Guid id, CancellationToken ct)
    {
        var po = await _db.PurchaseOrders.Include(p => p.Lines).FirstOrDefaultAsync(p => p.Id == id, ct);
        if (po is null) return NotFound();
        var result = po.Send(_currentUser.UserName);
        if (result.IsFailure) return BadRequest(new { error = result.Error.Message });
        await _db.SaveChangesAsync(ct);
        return Ok(po);
    }

    /// <summary>
    /// Recepción: genera movimientos de entrada por línea, actualiza el stock
    /// y publica PurchaseOrderReceived → Finanzas crea la CxP.
    /// </summary>
    [HttpPost("{id:guid}/receive")]
    [RequirePermission("logistics.purchases.receive")]
    public async Task<IActionResult> Receive(Guid id, [FromBody] ReceiveRequest request, CancellationToken ct)
    {
        var po = await _db.PurchaseOrders.Include(p => p.Lines).FirstOrDefaultAsync(p => p.Id == id, ct);
        if (po is null) return NotFound();
        if (!await _db.Warehouses.AnyAsync(w => w.Id == request.WarehouseId, ct))
            return BadRequest(new { error = "Almacén no encontrado." });

        var result = po.Receive(request.WarehouseId);
        if (result.IsFailure) return BadRequest(new { error = result.Error.Message });

        foreach (var line in po.Lines)
        {
            _db.StockMovements.Add(new StockMovement
            {
                ProductId = line.ProductId,
                WarehouseId = request.WarehouseId,
                Type = "In",
                Quantity = line.Quantity,
                UnitCost = line.UnitPrice,
                Reference = po.Number,
                TenantId = po.TenantId
            });

            var stock = await _db.StockItems.FirstOrDefaultAsync(
                s => s.ProductId == line.ProductId && s.WarehouseId == request.WarehouseId, ct);
            if (stock is null)
            {
                _db.StockItems.Add(new StockItem
                {
                    ProductId = line.ProductId,
                    WarehouseId = request.WarehouseId,
                    Quantity = line.Quantity,
                    TenantId = po.TenantId
                });
            }
            else
            {
                stock.Quantity += line.Quantity;
            }
        }

        await _db.SaveChangesAsync(ct);
        return Ok(po);
    }
}
