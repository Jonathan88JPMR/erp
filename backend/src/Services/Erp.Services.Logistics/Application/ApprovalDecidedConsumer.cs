using Erp.Services.Logistics.Infrastructure;
using Erp.SharedKernel.Contracts;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Erp.Services.Logistics.Application;

/// <summary>Consume ApprovalDecided de Sistemas y resuelve el estado de la orden de compra.</summary>
public class ApprovalDecidedConsumer(
    LogisticsDbContext db,
    ILogger<ApprovalDecidedConsumer> logger) : IConsumer<ApprovalDecided>
{
    public async Task Consume(ConsumeContext<ApprovalDecided> context)
    {
        var msg = context.Message;
        if (msg.SourceService != "Logistics" || msg.EntityType != "PurchaseOrder")
            return;

        var po = await db.PurchaseOrders.IgnoreQueryFilters()
            .FirstOrDefaultAsync(p => p.Id == msg.EntityId && p.TenantId == msg.TenantId);
        if (po is null)
        {
            logger.LogWarning("ApprovalDecided para PO {Id} inexistente", msg.EntityId);
            return;
        }

        var result = po.ResolveApproval(msg.Approved);
        if (result.IsFailure)
        {
            logger.LogInformation("PO {Id} no estaba pendiente ({Status}), se omite", po.Id, po.Status);
            return;
        }

        await db.SaveChangesAsync();
        logger.LogInformation("PO {Number} {Status} por aprobación de {By}",
            po.Number, po.Status, msg.DecidedBy);
    }
}
