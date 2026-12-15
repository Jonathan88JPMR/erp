using System.Text.Json;
using Erp.Services.Systems.Domain;
using Erp.Services.Systems.Infrastructure;
using Erp.SharedKernel.Contracts;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Erp.Services.Systems.Application;

/// <summary>
/// Consume EntityChangedAudit de todos los servicios y los persiste en la
/// auditoría central. Idempotente por EventId.
/// </summary>
public class AuditConsumer(
    SystemsDbContext db,
    ILogger<AuditConsumer> logger) : IConsumer<EntityChangedAudit>
{
    public async Task Consume(ConsumeContext<EntityChangedAudit> context)
    {
        var msg = context.Message;

        if (await db.AuditLogs.IgnoreQueryFilters().AnyAsync(a => a.EventId == msg.EventId))
            return;

        db.AuditLogs.Add(new AuditLog
        {
            TenantId = msg.TenantId,
            Action = msg.Action,
            EntityName = msg.EntityName,
            EntityId = msg.EntityId.ToString(),
            ChangedBy = msg.ChangedBy,
            OccurredOnUtc = msg.OccurredOnUtc,
            EventId = msg.EventId,
            Payload = JsonSerializer.Serialize(msg)
        });
        await db.SaveChangesAsync();
        logger.LogDebug("Auditoría registrada: {Entity} {Action}", msg.EntityName, msg.Action);
    }
}
