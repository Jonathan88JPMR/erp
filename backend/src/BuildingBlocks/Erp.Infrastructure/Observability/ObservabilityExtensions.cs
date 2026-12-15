using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace Erp.Infrastructure.Observability;

public static class ObservabilityExtensions
{
    /// <summary>
    /// OpenTelemetry: trazas (ASP.NET + HttpClient + MassTransit) y métricas de runtime.
    /// Solo exporta por OTLP si Otlp:Endpoint está configurado (ej. Jaeger/Collector).
    /// </summary>
    public static IServiceCollection AddErpObservability(
        this IServiceCollection services, IConfiguration configuration, string serviceName)
    {
        var otlpEndpoint = configuration["Otlp:Endpoint"];

        services.AddOpenTelemetry()
            .ConfigureResource(r => r.AddService(serviceName))
            .WithTracing(t =>
            {
                t.AddAspNetCoreInstrumentation();
                t.AddHttpClientInstrumentation();
                // MassTransit publica spans en el ActivitySource "MassTransit".
                t.AddSource("MassTransit");
                if (!string.IsNullOrEmpty(otlpEndpoint))
                    t.AddOtlpExporter(o => o.Endpoint = new Uri(otlpEndpoint));
            })
            .WithMetrics(m =>
            {
                m.AddAspNetCoreInstrumentation();
                m.AddHttpClientInstrumentation();
                m.AddRuntimeInstrumentation();
                if (!string.IsNullOrEmpty(otlpEndpoint))
                    m.AddOtlpExporter(o => o.Endpoint = new Uri(otlpEndpoint));
            });

        return services;
    }
}
