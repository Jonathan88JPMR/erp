using Erp.Services.Systems.Domain;
using Erp.Services.Systems.Infrastructure;
using Erp.SharedKernel.Contracts;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace Erp.Services.Systems.Application;

/// <summary>
/// Consume NotificationRequested de cualquier servicio y persiste la
/// notificación (dirigida a un usuario o broadcast de la empresa).
/// </summary>
public class NotificationRequestedConsumer(
    SystemsDbContext db,
    ILogger<NotificationRequestedConsumer> logger) : IConsumer<NotificationRequested>
{
    public async Task Consume(ConsumeContext<NotificationRequested> context)
    {
        var msg = context.Message;

        db.Notifications.Add(new Notification
        {
            TenantId = msg.TenantId,
            Title = msg.Title,
            Message = msg.Message,
            Type = msg.Type,
            TargetUserId = msg.TargetUserId
        });
        await db.SaveChangesAsync();

        logger.LogInformation("Notificación '{Title}' creada para {User} en tenant {Tenant}",
            msg.Title, msg.TargetUserId ?? "broadcast", msg.TenantId);
    }
}
