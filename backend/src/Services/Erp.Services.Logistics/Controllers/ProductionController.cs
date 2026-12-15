using Erp.Infrastructure.Persistence;
using Erp.Infrastructure.Security;
using Erp.Services.Logistics.Domain;
using Erp.Services.Logistics.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Logistics.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductionController(LogisticsDbContext db, ISequenceGenerator sequences) : ControllerBase
{
    [HttpGet("boms")]
    public async Task<IActionResult> GetBoms(CancellationToken ct)
        => Ok(await db.BillOfMaterials.Include(b => b.Lines).Take(100).ToListAsync(ct));

    [HttpPost("boms")]
    [RequirePermission("logistics.manufacturing.create")]
    public async Task<IActionResult> CreateBom([FromBody] BillOfMaterial entity, CancellationToken ct)
    {
        db.BillOfMaterials.Add(entity);
        await db.SaveChangesAsync(ct);
        return Ok(entity);
    }

    [HttpGet("orders")]
    public async Task<IActionResult> GetOrders(CancellationToken ct)
        => Ok(await db.ProductionOrders.OrderByDescending(o => o.CreatedAtUtc).Take(100).ToListAsync(ct));

    [HttpPost("orders")]
    [RequirePermission("logistics.manufacturing.create")]
    public async Task<IActionResult> CreateOrder([FromBody] ProductionOrder entity, CancellationToken ct)
    {
        entity.Number = await sequences.NextAsync("ProductionOrder", "OP", 6, ct);
        db.ProductionOrders.Add(entity);
        await db.SaveChangesAsync(ct);
        return Ok(entity);
    }

    /// <summary>
    /// Completa la orden: descuenta componentes del BOM (Out) e ingresa
    /// el producto terminado (In). Falla si falta stock de algún insumo.
    /// </summary>
    [HttpPost("orders/{id:guid}/complete")]
    [RequirePermission("logistics.manufacturing.complete")]
    public async Task<IActionResult> Complete(Guid id, CancellationToken ct)
    {
        var order = await db.ProductionOrders.FirstOrDefaultAsync(o => o.Id == id, ct);
        if (order is null) return NotFound();

        var bom = await db.BillOfMaterials.Include(b => b.Lines)
            .FirstOrDefaultAsync(b => b.ProductId == order.ProductId, ct);
        if (bom is null || bom.Lines.Count == 0)
            return BadRequest(new { error = "El producto no tiene lista de materiales (BOM)." });

        // Validar stock de componentes antes de mutar nada.
        foreach (var line in bom.Lines)
        {
            var needed = line.Quantity * order.Quantity;
            var stock = await db.StockItems.FirstOrDefaultAsync(
                s => s.ProductId == line.ComponentProductId && s.WarehouseId == order.WarehouseId, ct);
            if (stock is null || stock.Quantity < needed)
                return BadRequest(new { error = $"Stock insuficiente del componente {line.ComponentProductId}." });
        }

        var result = order.Complete();
        if (result.IsFailure) return BadRequest(new { error = result.Error!.Message });

        foreach (var line in bom.Lines)
        {
            var qty = line.Quantity * order.Quantity;
            var stock = await db.StockItems.FirstAsync(
                s => s.ProductId == line.ComponentProductId && s.WarehouseId == order.WarehouseId, ct);
            stock.Quantity -= qty;
            db.StockMovements.Add(new StockMovement
            {
                ProductId = line.ComponentProductId,
                WarehouseId = order.WarehouseId,
                Type = "Out",
                Quantity = qty,
                Reference = order.Number,
                TenantId = order.TenantId
            });
        }

        var finished = await db.StockItems.FirstOrDefaultAsync(
            s => s.ProductId == order.ProductId && s.WarehouseId == order.WarehouseId, ct);
        if (finished is null)
        {
            db.StockItems.Add(new StockItem
            {
                ProductId = order.ProductId, WarehouseId = order.WarehouseId,
                Quantity = order.Quantity, TenantId = order.TenantId
            });
        }
        else
        {
            finished.Quantity += order.Quantity;
        }
        db.StockMovements.Add(new StockMovement
        {
            ProductId = order.ProductId,
            WarehouseId = order.WarehouseId,
            Type = "In",
            Quantity = order.Quantity,
            Reference = order.Number,
            TenantId = order.TenantId
        });

        await db.SaveChangesAsync(ct);
        return Ok(order);
    }
}
