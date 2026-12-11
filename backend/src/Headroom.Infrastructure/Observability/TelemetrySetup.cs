using Azure.Monitor.OpenTelemetry.Exporter;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace Headroom.Infrastructure.Observability;

/// <summary>
/// OpenTelemetry traces and metrics (BLU-003 §1.1, GOV-006). HttpClient and EF Core instrumentation are always
/// on; the host adds its own (ASP.NET Core). The Azure Monitor exporter is added only when
/// <c>APPLICATIONINSIGHTS_CONNECTION_STRING</c> is set, so local runs export nothing.
/// </summary>
public static class TelemetrySetup
{
    /// <summary>Configuration key for the Azure Monitor connection string (BLU-003 §10).</summary>
    public const string ConnectionStringKey = "APPLICATIONINSIGHTS_CONNECTION_STRING";

    /// <summary>Registers OpenTelemetry.</summary>
    /// <param name="services">Service collection.</param>
    /// <param name="configuration">Configuration root.</param>
    /// <param name="serviceName">Resource service name.</param>
    /// <param name="tracing">Host-specific tracing instrumentation.</param>
    /// <param name="metrics">Host-specific metrics instrumentation.</param>
    /// <returns>The same collection.</returns>
    public static IServiceCollection AddHeadroomTelemetry(
        this IServiceCollection services,
        IConfiguration configuration,
        string serviceName,
        Action<TracerProviderBuilder>? tracing = null,
        Action<MeterProviderBuilder>? metrics = null)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        var azureMonitor = configuration[ConnectionStringKey];
        services.AddOpenTelemetry()
            .ConfigureResource(r => r.AddService(serviceName))
            .WithTracing(t =>
            {
                t.AddHttpClientInstrumentation().AddEntityFrameworkCoreInstrumentation();
                tracing?.Invoke(t);
                if (!string.IsNullOrWhiteSpace(azureMonitor))
                {
                    t.AddAzureMonitorTraceExporter(o => o.ConnectionString = azureMonitor);
                }
            })
            .WithMetrics(m =>
            {
                m.AddHttpClientInstrumentation();
                metrics?.Invoke(m);
                if (!string.IsNullOrWhiteSpace(azureMonitor))
                {
                    m.AddAzureMonitorMetricExporter(o => o.ConnectionString = azureMonitor);
                }
            });
        return services;
    }
}
