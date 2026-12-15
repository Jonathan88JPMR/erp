using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Erp.Infrastructure.Jobs;

/// <summary>
/// BackgroundService que ejecuta RunAsync en intervalos fijos. Cada ejecución
/// crea un scope DI propio (sin contexto de tenant/HTTP): usar IgnoreQueryFilters
/// o NextForTenantAsync para operar por empresa.
/// </summary>
public abstract class RecurringJob(IServiceScopeFactory scopeFactory, ILogger logger) : BackgroundService
{
    /// <summary>Intervalo entre ejecuciones.</summary>
    protected abstract TimeSpan Interval { get; }

    /// <summary>Espera inicial antes de la primera ejecución (arranque del host).</summary>
    protected virtual TimeSpan InitialDelay => TimeSpan.FromSeconds(30);

    protected abstract Task RunAsync(IServiceProvider services, CancellationToken ct);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try { await Task.Delay(InitialDelay, stoppingToken); }
        catch (TaskCanceledException) { return; }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                await RunAsync(scope.ServiceProvider, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error en job {Job}", GetType().Name);
            }

            try { await Task.Delay(Interval, stoppingToken); }
            catch (TaskCanceledException) { return; }
        }
    }
}
