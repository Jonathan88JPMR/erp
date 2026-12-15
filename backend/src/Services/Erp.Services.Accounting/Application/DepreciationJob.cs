using Erp.Infrastructure.Jobs;
using Erp.Services.Accounting.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Erp.Services.Accounting.Application;

/// <summary>
/// Job mensual de depreciación: el día Jobs:DepreciationDayOfMonth (por defecto 1)
/// corre la depreciación del mes anterior para todos los tenants. Idempotente
/// por SourceEvent, así que reintentos y re-ejecuciones son seguros.
/// </summary>
public class DepreciationJob(IServiceScopeFactory scopeFactory, IConfiguration configuration,
    ILogger<DepreciationJob> logger) : RecurringJob(scopeFactory, logger)
{
    protected override TimeSpan Interval => TimeSpan.FromHours(24);

    protected override async Task RunAsync(IServiceProvider services, CancellationToken ct)
    {
        if (!string.Equals(configuration["Jobs:DepreciationEnabled"], "true", StringComparison.OrdinalIgnoreCase)
            && configuration["Jobs:DepreciationEnabled"] is not null)
            return;

        var runDay = int.TryParse(configuration["Jobs:DepreciationDayOfMonth"], out var d) ? d : 1;
        var today = DateTime.UtcNow.Date;
        if (today.Day != runDay)
            return;

        var period = today.AddMonths(-1).ToString("yyyy-MM");
        var service = services.GetRequiredService<DepreciationService>();
        var count = await service.RunForAllTenantsAsync(period, ct);
        if (count > 0)
            logger.LogInformation("Depreciación {Period}: {Count} asientos generados", period, count);
    }
}
