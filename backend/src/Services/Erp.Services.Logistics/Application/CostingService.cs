using Erp.Infrastructure.Tenancy;
using Erp.Services.Logistics.Domain;
using Erp.Services.Logistics.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Erp.Services.Logistics.Application;

/// <summary>
/// Valorización de inventario: registra capas de costo en cada entrada y las
/// consume en cada salida según el método de la empresa
/// (costingMethod en Company.Parameters: "PEPS", "UEPS" o "Promedio";
/// por defecto Logistics:CostingMethod o PEPS).
/// </summary>
public class CostingService(
    LogisticsDbContext db,
    ICompanyParameters parameters,
    IConfiguration configuration)
{
    public async Task<string> MethodAsync(CancellationToken ct = default)
    {
        var method = (await parameters.GetStringAsync("costingMethod", ct))
            ?? configuration["Logistics:CostingMethod"] ?? "PEPS";
        return method.ToUpperInvariant() switch
        {
            "UEPS" or "LIFO" => "UEPS",
            "PROMEDIO" or "PROMEDIOPONDERADO" or "AVERAGE" or "WEIGHTEDAVERAGE" => "Promedio",
            _ => "PEPS"
        };
    }

    /// <summary>
    /// Ingreso de stock: crea capa de costo (si hay costo), actualiza el
    /// promedio/último costo y registra el movimiento de kardex.
    /// </summary>
    public async Task<StockItem> AddStockAsync(
        Guid productId, Guid warehouseId, decimal quantity, decimal? unitCost,
        string reference, Guid tenantId, CancellationToken ct = default)
    {
        var stock = await db.StockItems.IgnoreQueryFilters()
            .FirstOrDefaultAsync(s => s.ProductId == productId
                && s.WarehouseId == warehouseId && s.TenantId == tenantId, ct);
        if (stock is null)
        {
            stock = new StockItem
            {
                TenantId = tenantId, ProductId = productId,
                WarehouseId = warehouseId, Quantity = 0
            };
            db.StockItems.Add(stock);
        }

        var method = await MethodAsync(ct);
        if (unitCost is { } cost)
        {
            if (method == "Promedio")
            {
                var newQty = stock.Quantity + quantity;
                stock.UnitCost = newQty > 0
                    ? (stock.Quantity * stock.UnitCost + quantity * cost) / newQty
                    : cost;
            }
            else
            {
                stock.UnitCost = cost; // PEPS/UEPS: muestra el último costo ingresado
            }

            db.InventoryLayers.Add(new InventoryLayer
            {
                TenantId = tenantId,
                ProductId = productId,
                WarehouseId = warehouseId,
                InitialQuantity = quantity,
                RemainingQuantity = quantity,
                UnitCost = cost,
                Reference = reference
            });
        }

        stock.Quantity += quantity;
        db.StockMovements.Add(new StockMovement
        {
            TenantId = tenantId,
            ProductId = productId,
            WarehouseId = warehouseId,
            Type = "In",
            Quantity = quantity,
            UnitCost = unitCost,
            Reference = reference
        });
        // Persiste para que operaciones consecutivas vean stock y capas actualizadas.
        await db.SaveChangesAsync(ct);
        return stock;
    }

    /// <summary>
    /// Salida de stock valorizada: consume capas PEPS (más antigua primero) o
    /// UEPS (más reciente primero); con "Promedio" usa el costo promedio vigente.
    /// Devuelve el costo total de la salida.
    /// </summary>
    public async Task<decimal> RemoveStockAsync(
        Guid productId, Guid warehouseId, decimal quantity,
        string reference, Guid tenantId, CancellationToken ct = default)
    {
        var stock = await db.StockItems.IgnoreQueryFilters()
            .FirstOrDefaultAsync(s => s.ProductId == productId
                && s.WarehouseId == warehouseId && s.TenantId == tenantId, ct);
        if (stock is null || stock.Quantity < quantity)
            throw new InvalidOperationException(
                $"Stock insuficiente de {productId} en el almacén {warehouseId}: disponible {stock?.Quantity ?? 0}, requerido {quantity}.");

        var method = await MethodAsync(ct);
        decimal totalCost;

        if (method == "Promedio")
        {
            totalCost = Math.Round(quantity * stock.UnitCost, 2);
        }
        else
        {
            var layers = await db.InventoryLayers.IgnoreQueryFilters()
                .Where(l => l.TenantId == tenantId && l.ProductId == productId
                            && l.WarehouseId == warehouseId && l.RemainingQuantity > 0)
                .ToListAsync(ct);
            layers = method == "UEPS"
                ? layers.OrderByDescending(l => l.DateUtc).ToList()
                : layers.OrderBy(l => l.DateUtc).ToList();

            totalCost = 0;
            var pending = quantity;
            foreach (var layer in layers)
            {
                if (pending <= 0) break;
                var take = Math.Min(pending, layer.RemainingQuantity);
                layer.RemainingQuantity -= take;
                totalCost += take * layer.UnitCost;
                pending -= take;
            }
            // Sin capas que cubran (stock histórico sin costo): usa el costo vigente.
            if (pending > 0)
                totalCost += pending * stock.UnitCost;
            totalCost = Math.Round(totalCost, 2);
        }

        stock.Quantity -= quantity;
        db.StockMovements.Add(new StockMovement
        {
            TenantId = tenantId,
            ProductId = productId,
            WarehouseId = warehouseId,
            Type = "Out",
            Quantity = quantity,
            UnitCost = quantity > 0 ? totalCost / quantity : 0,
            Reference = reference
        });
        // Persiste para que operaciones consecutivas vean stock y capas actualizadas.
        await db.SaveChangesAsync(ct);
        return totalCost;
    }
}
