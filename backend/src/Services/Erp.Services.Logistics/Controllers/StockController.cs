using Erp.Infrastructure.Security;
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

    public StockController(LogisticsDbContext db) => _db = db;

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
        decimal Quantity, string? Reference);

    /// <summary>Ajuste manual de inventario (entrada/salida).</summary>
    [HttpPost("movements")]
    [RequirePermission("logistics.stock.adjust")]
    public async Task<IActionResult> AddMovement([FromBody] MovementRequest request, CancellationToken ct)
    {
        if (request.Type is not ("In" or "Out"))
            return BadRequest(new { error = "Type debe ser In u Out." });

        var stock = await _db.StockItems.FirstOrDefaultAsync(
            s => s.ProductId == request.ProductId && s.WarehouseId == request.WarehouseId, ct);
        if (stock is null)
        {
            if (request.Type == "Out")
                return BadRequest(new { error = "No hay stock para dar salida." });
            stock = new StockItem { ProductId = request.ProductId, WarehouseId = request.WarehouseId };
            _db.StockItems.Add(stock);
        }

        if (request.Type == "Out" && stock.Quantity < request.Quantity)
            return BadRequest(new { error = $"Stock insuficiente: disponible {stock.Quantity}." });

        stock.Quantity += request.Type == "In" ? request.Quantity : -request.Quantity;
        _db.StockMovements.Add(new StockMovement
        {
            ProductId = request.ProductId,
            WarehouseId = request.WarehouseId,
            Type = request.Type,
            Quantity = request.Quantity,
            Reference = request.Reference ?? "AJUSTE"
        });
        await _db.SaveChangesAsync(ct);
        return Ok(stock);
    }
}
