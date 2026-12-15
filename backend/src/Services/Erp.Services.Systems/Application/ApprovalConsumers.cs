using Erp.Services.Systems.Domain;
using Erp.Services.Systems.Infrastructure;
using Erp.SharedKernel.Contracts;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Erp.Services.Systems.Application;

/// <summary>
/// Consume ApprovalRequested: si hay regla activa aplicable crea una solicitud
/// pendiente (+ notificación); si no hay regla, auto-aprueba publicando
/// ApprovalDecided inmediatamente.
/// </summary>
public class ApprovalRequestedConsumer(
    SystemsDbContext db,
    IPublishEndpoint bus,
    ILogger<ApprovalRequestedConsumer> logger) : IConsumer<ApprovalRequested>
{
    public async Task Consume(ConsumeContext<ApprovalRequested> context)
    {
        var msg = context.Message;

        if (await db.ApprovalRequests.IgnoreQueryFilters()
                .AnyAsync(r => r.EntityType == msg.EntityType && r.EntityId == msg.EntityId))
            return;

        var ruleApplies = await db.ApprovalRules.IgnoreQueryFilters()
            .AnyAsync(r => r.IsActive && r.EntityType == msg.EntityType && r.MinAmount <= msg.Amount);

        var request = new ApprovalRequest
        {
            TenantId = msg.TenantId,
            SourceService = msg.SourceService,
            EntityType = msg.EntityType,
            EntityId = msg.EntityId,
            Amount = msg.Amount,
            Currency = msg.Currency,
            Description = msg.Description,
            RequestedBy = msg.RequestedBy,
            Status = ruleApplies ? "Pending" : "AutoApproved",
            DecidedBy = ruleApplies ? null : "system",
            DecidedAtUtc = ruleApplies ? null : DateTime.UtcNow
        };
        db.ApprovalRequests.Add(request);

        if (ruleApplies)
        {
            db.Notifications.Add(new Notification
            {
                TenantId = msg.TenantId,
                Title = $"Aprobación pendiente: {msg.EntityType}",
                Message = $"{msg.Description} por {msg.Amount} {msg.Currency}",
                Type = "approval"
            });
            logger.LogInformation("Aprobación pendiente creada: {Type} {Id} ({Amount})",
                msg.EntityType, msg.EntityId, msg.Amount);
        }
        else
        {
            await bus.Publish(new ApprovalDecided
            {
                TenantId = msg.TenantId,
                SourceService = msg.SourceService,
                EntityType = msg.EntityType,
                EntityId = msg.EntityId,
                Approved = true,
                DecidedBy = "system",
                Comment = "Sin regla aplicable: auto-aprobado"
            });
            logger.LogInformation("Auto-aprobado sin regla: {Type} {Id}", msg.EntityType, msg.EntityId);
        }

        await db.SaveChangesAsync();
    }
}
