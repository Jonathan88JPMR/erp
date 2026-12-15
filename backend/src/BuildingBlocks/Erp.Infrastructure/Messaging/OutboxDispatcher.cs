using System.Text.Json;
using Erp.Infrastructure.Persistence;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Erp.Infrastructure.Messaging;

/// <summary>
/// Publica los OutboxMessage pendientes al bus (RabbitMQ) y los marca como procesados.
/// Garantiza entrega "at least once" de los eventos generados en SaveChanges.
/// </summary>
public sealed class OutboxDispatcher<TContext>(
    IServiceScopeFactory scopeFactory,
    ILogger<OutboxDispatcher<TContext>> logger) : BackgroundService
    where TContext : ErpDbContext
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await DispatchPendingAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error despachando el outbox");
            }

            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
        }
    }

    private async Task DispatchPendingAsync(CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TContext>();
        var bus = scope.ServiceProvider.GetRequiredService<IPublishEndpoint>();

        var pending = await db.OutboxMessages
            .Where(m => m.ProcessedOnUtc == null && m.Error == null)
            .OrderBy(m => m.OccurredOnUtc)
            .Take(20)
            .ToListAsync(ct);

        foreach (var message in pending)
        {
            try
            {
                var type = Type.GetType(message.Type);
                var payload = type is null ? null : JsonSerializer.Deserialize(message.Payload, type);

                if (payload is null)
                {
                    message.Error = $"No se pudo deserializar el tipo '{message.Type}'.";
                }
                else
                {
                    await bus.Publish(payload, type!, ct);
                    message.ProcessedOnUtc = DateTime.UtcNow;
                }
            }
            catch (Exception ex)
            {
                message.Error = ex.Message;
                logger.LogWarning("No se pudo publicar el evento {Type}: {Error}", message.Type, ex.Message);
            }
        }

        if (pending.Count > 0)
            await db.SaveChangesAsync(ct);
    }
}
