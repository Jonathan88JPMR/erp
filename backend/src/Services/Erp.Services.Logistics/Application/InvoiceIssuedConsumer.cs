using Erp.Services.Logistics.Infrastructure;
using Erp.SharedKernel.Contracts;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Erp.Services.Logistics.Application;

/// <summary>
/// Consume InvoiceIssued (Ventas): descuenta stock valorizado de las líneas con
/// ProductId en el almacén por defecto del tenant (primera bodega o
/// Logistics:DefaultWarehouseName) y publica CostOfGoodsSold → Contabilidad
/// asienta el costo de ventas. Una nota de crédito devuelve el stock.
/// </summary>
public class InvoiceIssuedConsumer(
    LogisticsDbContext db,
    CostingService costing,
    IPublishEndpoint bus,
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
        decimal totalCost = 0;
        var moved = false;

        foreach (var line in msg.Lines)
        {
            if (line.ProductId is null || line.Quantity <= 0) continue;

            try
            {
                if (isReturn)
                {
                    // La mercadería retorna al último costo conocido.
                    var lastCost = await db.StockItems.IgnoreQueryFilters()
                        .Where(s => s.TenantId == msg.TenantId && s.ProductId == line.ProductId
                                    && s.WarehouseId == warehouse.Id)
                        .Select(s => s.UnitCost)
                        .FirstOrDefaultAsync();
                    await costing.AddStockAsync(line.ProductId.Value, warehouse.Id,
                        line.Quantity, lastCost > 0 ? lastCost : null, msg.Number, msg.TenantId);
                    totalCost -= line.Quantity * lastCost;
                }
                else
                {
                    totalCost += await costing.RemoveStockAsync(line.ProductId.Value,
                        warehouse.Id, line.Quantity, msg.Number, msg.TenantId);
                }
                moved = true;
            }
            catch (InvalidOperationException ex)
            {
                logger.LogWarning("{Error}; se omite línea de {Number}", ex.Message, msg.Number);
            }
        }

        if (!moved) return;

        await db.SaveChangesAsync();

        if (totalCost != 0)
        {
            var method = await costing.MethodAsync();
            await bus.Publish(new CostOfGoodsSold
            {
                TenantId = msg.TenantId,
                InvoiceId = msg.InvoiceId,
                Number = msg.Number,
                TotalCost = totalCost,
                Currency = msg.Currency,
                CostingMethod = method
            }, context.CancellationToken);
        }
    }
}
