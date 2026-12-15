using Erp.Services.Logistics.Domain;
using Erp.Services.Logistics.Infrastructure;
using Erp.SharedKernel.Contracts;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Erp.Services.Logistics.Application;

/// <summary>
/// Consume InvoiceIssued (Ventas): descuenta stock de las líneas con ProductId
/// en el almacén por defecto del tenant (primera bodega o Logistics:DefaultWarehouseName).
/// </summary>
public class InvoiceIssuedConsumer(
    LogisticsDbContext db,
    IConfiguration configuration,
    ILogger<InvoiceIssuedConsumer> logger) : IConsumer<InvoiceIssued>
{
    public async Task Consume(ConsumeContext<InvoiceIssued> context)
    {
        var msg = context.Message;
        if (msg.Lines.Count == 0) return;

        var warehouseCode = configuration["Logistics:DefaultWarehouseName"];
        var warehouse = await db.Warehouses.IgnoreQueryFilters()
            .Where(w => w.TenantId == msg.TenantId)
            .OrderBy(w => w.Name)
            .FirstOrDefaultAsync(w => warehouseCode == null || w.Name == warehouseCode);
        if (warehouse is null)
        {
            logger.LogWarning("Sin almacén para descontar stock de {Number}", msg.Number);
            return;
        }

        // Una nota de crédito devuelve el stock al almacén (movimiento In).
        var isReturn = msg.DocumentType == "NotaCredito";
        var moved = false;
        foreach (var line in msg.Lines)
        {
            if (line.ProductId is null || line.Quantity <= 0) continue;

            var stock = await db.StockItems.IgnoreQueryFilters().FirstOrDefaultAsync(
                s => s.ProductId == line.ProductId && s.WarehouseId == warehouse.Id
                     && s.TenantId == msg.TenantId);
            if (stock is null)
            {
                if (isReturn)
                {
                    stock = new StockItem
                    {
                        TenantId = msg.TenantId, ProductId = line.ProductId.Value,
                        WarehouseId = warehouse.Id, Quantity = 0
                    };
                    db.StockItems.Add(stock);
                }
                else
                {
                    logger.LogWarning("Sin stock de {Product} para {Number}; se omite",
                        line.ProductId, msg.Number);
                    continue;
                }
            }
            if (!isReturn && stock.Quantity < line.Quantity)
            {
                logger.LogWarning("Stock insuficiente de {Product} para {Number}; se omite",
                    line.ProductId, msg.Number);
                continue;
            }

            stock.Quantity += isReturn ? line.Quantity : -line.Quantity;
            db.StockMovements.Add(new StockMovement
            {
                TenantId = msg.TenantId,
                ProductId = line.ProductId.Value,
                WarehouseId = warehouse.Id,
                Type = isReturn ? "In" : "Out",
                Quantity = line.Quantity,
                Reference = msg.Number
            });
            moved = true;
        }

        if (moved) await db.SaveChangesAsync();
    }
}
