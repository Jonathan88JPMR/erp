using Erp.Infrastructure.Jobs;
using Erp.Services.CRM.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Erp.Services.CRM.Application;

/// <summary>
/// Mantenimiento periódico de alquileres para todos los tenants:
/// libera reservas vencidas (propiedad vuelve a Available).
/// Intervalo: Jobs:RentalMaintenanceMinutes (por defecto 60).
/// </summary>
public class RentalMaintenanceJob(IServiceScopeFactory scopeFactory, IConfiguration configuration,
    ILogger<RentalMaintenanceJob> logger) : RecurringJob(scopeFactory, logger)
{
    protected override TimeSpan Interval
        => TimeSpan.FromMinutes(int.TryParse(configuration["Jobs:RentalMaintenanceMinutes"], out var m) ? m : 60);

    protected override async Task RunAsync(IServiceProvider services, CancellationToken ct)
    {
        var db = services.GetRequiredService<CRMDbContext>();
        var now = DateTime.UtcNow;

        var expired = await db.Reservations.IgnoreQueryFilters()
            .Where(r => r.Status == "Active" && r.ExpiresAtUtc < now)
            .Include(r => r.Property)
            .ToListAsync(ct);

        foreach (var r in expired)
        {
            r.Expire();
            if (r.Property is not null)
                r.Property.Status = "Available";
        }

        if (expired.Count > 0)
        {
            await db.SaveChangesAsync(ct);
            logger.LogInformation("Reservas vencidas liberadas: {Count}", expired.Count);
        }
    }
}
