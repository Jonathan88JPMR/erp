using Erp.Infrastructure.Security;
using Erp.Infrastructure.Tenancy;
using Erp.Services.Logistics.Application;
using Erp.Services.Logistics.Domain;
using Erp.Services.Logistics.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Erp.Services.Logistics.Controllers;

[ApiController]
[Route("api/stock")]
public class StockController : ControllerBase
{
    private readonly LogisticsDbContext _db;
    private readonly CostingService _costing;
    private readonly ITenantContext _tenant;

    public StockController(LogisticsDbContext db, CostingService costing, ITenantContext tenant)
    {
        _db = db;
        _costing = costing;
        _tenant = tenant;
    }

    /// <summary>Stock actual por almacén (o todos).</summary>
    [HttpGet]
    public async Task<IActionResult> GetStock([FromQuery] Guid? warehouseId, CancellationToken ct)
    {
        var query = _db.StockItems.Include(s => s.Product).Include(s => s.Warehouse).AsQueryable();
        if (warehouseId.HasValue)
            query = query.Where(s => s.WarehouseId == warehouseId);
        return Ok(await query.OrderBy(s => s.Product!.Sku).ToListAsync(ct));
    }

    /// <summary>Kardex de un producto.</summary>
    [HttpGet("kardex/{productId:guid}")]
    public async Task<IActionResult> Kardex(Guid productId, CancellationToken ct)
        => Ok(await _db.StockMovements
            .Where(m => m.ProductId == productId)
            .OrderBy(m => m.Date)
            .ToListAsync(ct));

    public record MovementRequest(Guid ProductId, Guid WarehouseId, string Type,
        decimal Quantity, string? Reference, decimal? UnitCost, string? Bin);

    /// <summary>Ajuste manual de inventario (entrada/salida) valorizado.</summary>
    [HttpPost("movements")]
    [RequirePermission("logistics.stock.adjust")]
    public async Task<IActionResult> AddMovement([FromBody] MovementRequest request, CancellationToken ct)
    {
        if (request.Type is not ("In" or "Out"))
            return BadRequest(new { error = "Type debe ser In u Out." });
        if (request.Quantity <= 0)
            return BadRequest(new { error = "La cantidad debe ser mayor a cero." });

        var reference = request.Reference ?? "AJUSTE";
        try
        {
            if (request.Type == "In")
            {
                var stock = await _costing.AddStockAsync(request.ProductId, request.WarehouseId,
                    request.Quantity, request.UnitCost, reference, _tenant.TenantId, ct);
                if (request.Bin is not null) stock.Bin = request.Bin;
                await _db.SaveChangesAsync(ct);
                return Ok(stock);
            }

            var cost = await _costing.RemoveStockAsync(request.ProductId, request.WarehouseId,
                request.Quantity, reference, _tenant.TenantId, ct);
            await _db.SaveChangesAsync(ct);
            return Ok(new { productId = request.ProductId, request.WarehouseId, cost });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
}
