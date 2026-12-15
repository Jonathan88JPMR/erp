using System.Reflection;
using Erp.Infrastructure.Messaging;
using Erp.Infrastructure.Persistence;
using Erp.Infrastructure.Tenancy;
using MassTransit;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Erp.Infrastructure.Extensions;

public static class ErpServiceCollectionExtensions
{
    /// <summary>Controllers con JSON tolerante a ciclos de navegación EF (parent↔child).</summary>
    public static IMvcBuilder AddErpControllers(this IServiceCollection services)
        => services.AddControllers().AddJsonOptions(options =>
            options.JsonSerializerOptions.ReferenceHandler =
                System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles);

    /// <summary>Regresa tenancy + usuario actual + middleware.</summary>
    public static IServiceCollection AddErpTenancy(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<ITenantContext, TenantContext>();
        services.AddScoped<ICurrentUser, CurrentUser>();
        return services;
    }

    public static IApplicationBuilder UseErpTenancy(this IApplicationBuilder app)
        => app.UseMiddleware<TenantMiddleware>();

    /// <summary>Cliente de parámetros por empresa (Tenant service) con caché y reenvío de JWT.</summary>
    public static IServiceCollection AddErpCompanyParameters(this IServiceCollection services)
    {
        services.AddMemoryCache();
        services.AddHttpClient("tenant");
        services.AddScoped<ICompanyParameters, TenantCompanyParameters>();
        return services;
    }

    /// <summary>
    /// Registra el DbContext con el motor configurado en
    /// Database:Provider ("SqlServer" | "Postgres") y cadena
    /// ConnectionStrings:{Provider} | ConnectionStrings:Default.
    /// </summary>
    public static IServiceCollection AddErpDbContext<TContext>(
        this IServiceCollection services, IConfiguration configuration)
        where TContext : ErpDbContext
    {
        var provider = configuration["Database:Provider"] ?? "SqlServer";

        services.AddDbContext<TContext>(options =>
        {
            switch (provider)
            {
                case "InMemory":
                    // Desarrollo/pruebas sin infraestructura (no relacional).
                    options.UseInMemoryDatabase(typeof(TContext).Name);
                    break;
                case "Postgres" or "PostgreSQL" or "Npgsql":
                    options.UseNpgsql(GetConnectionString(configuration, provider));
                    break;
                default:
                    options.UseSqlServer(GetConnectionString(configuration, provider));
                    break;
            }
        });

        services.AddHealthChecks().AddDbContextCheck<TContext>();
        return services;
    }

    private static string GetConnectionString(IConfiguration configuration, string provider)
        => configuration.GetConnectionString(provider)
            ?? configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException(
                $"Cadena de conexión no configurada para el proveedor '{provider}'.");

    /// <summary>
    /// Bus de eventos de integración. Si RabbitMq:Host está configurado usa
    /// RabbitMQ (MassTransit); si no, transporte en memoria para desarrollo.
    /// Registra los consumers del/los assemblies indicados.
    /// </summary>
    public static IServiceCollection AddErpMessaging(
        this IServiceCollection services, IConfiguration configuration,
        params Assembly[] consumerAssemblies)
    {
        services.AddMassTransit(x =>
        {
            foreach (var assembly in consumerAssemblies)
                x.AddConsumers(assembly);

            // Cada servicio necesita sus propias colas: sin prefijo, dos
            // consumers con el mismo nombre en servicios distintos compiten
            // por la misma cola de RabbitMQ y solo uno procesa el mensaje.
            var service = consumerAssemblies[0].GetName().Name!.Split('.').Last().ToLowerInvariant();
            x.SetEndpointNameFormatter(new KebabCaseEndpointNameFormatter(service, false));

            var rabbitHost = configuration["RabbitMq:Host"];
            if (!string.IsNullOrEmpty(rabbitHost))
            {
                x.UsingRabbitMq((ctx, cfg) =>
                {
                    cfg.Host(rabbitHost, "/", h =>
                    {
                        h.Username(configuration["RabbitMq:Username"] ?? "erp");
                        h.Password(configuration["RabbitMq:Password"] ?? "erp");
                    });
                    cfg.ConfigureEndpoints(ctx);
                });
            }
            else
            {
                x.UsingInMemory((ctx, cfg) => cfg.ConfigureEndpoints(ctx));
            }
        });

        return services;
    }

    /// <summary>Numeradores correlativos por empresa/serie (tabla document_sequences del servicio).</summary>
    public static IServiceCollection AddErpSequences<TContext>(this IServiceCollection services)
        where TContext : ErpDbContext
    {
        services.AddScoped<ISequenceGenerator, SequenceGenerator<TContext>>();
        return services;
    }

    /// <summary>Worker que publica los eventos del outbox al bus.</summary>
    public static IServiceCollection AddErpOutbox<TContext>(this IServiceCollection services)
        where TContext : ErpDbContext
    {
        services.AddHostedService<OutboxDispatcher<TContext>>();
        return services;
    }

    /// <summary>
    /// Inicializa la base de datos al arrancar. InMemory usa EnsureCreated.
    /// Para proveedores relacionales aplica las migraciones EF pendientes
    /// (Database.Migrate) en desarrollo, o siempre si Database:AutoMigrate=true.
    /// </summary>
    public static async Task UseErpDatabaseAsync<TContext>(this WebApplication app)
        where TContext : ErpDbContext
    {
        var autoMigrate = string.Equals(
            app.Configuration["Database:AutoMigrate"], "true",
            StringComparison.OrdinalIgnoreCase);

        if (!app.Environment.IsDevelopment() && !autoMigrate)
            return;

        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TContext>();

        if (db.Database.IsRelational())
            await db.Database.MigrateAsync();
        else
            await db.Database.EnsureCreatedAsync();
    }
}
