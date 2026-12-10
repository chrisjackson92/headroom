using Microsoft.Extensions.Configuration;
using Serilog;
using Serilog.Events;
using Serilog.Formatting.Compact;

namespace Headroom.Infrastructure.Observability;

/// <summary>
/// Serilog configuration shared by the API and jobs hosts (GOV-006): compact JSON to stdout (Container Apps
/// ships stdout to Log Analytics), log-context enrichment (TraceId, JobName), and the redaction policy.
/// Sinks and enrichers registered in DI are added too, which is how tests capture events.
/// </summary>
public static class HeadroomLogging
{
    /// <summary>Applies the Headroom logging configuration.</summary>
    /// <param name="logger">Logger configuration.</param>
    /// <param name="configuration">App configuration (<c>Serilog</c> section for level overrides).</param>
    /// <param name="services">Root service provider.</param>
    /// <returns>The same configuration.</returns>
    public static LoggerConfiguration Configure(
        LoggerConfiguration logger, IConfiguration configuration, IServiceProvider services)
    {
        ArgumentNullException.ThrowIfNull(logger);
        return logger
            .MinimumLevel.Information()
            .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
            .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
            .ReadFrom.Configuration(configuration)
            .ReadFrom.Services(services)
            .Enrich.FromLogContext()
            .Enrich.With<RedactSensitivePropertiesEnricher>()
            .Destructure.With<RedactingDestructuringPolicy>()
            .WriteTo.Console(new RenderedCompactJsonFormatter());
    }
}
