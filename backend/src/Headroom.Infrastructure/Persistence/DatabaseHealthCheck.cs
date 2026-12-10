using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Headroom.Infrastructure.Persistence;

/// <summary>Readiness: the database is reachable (CON-002 §14 <c>/health/ready</c>).</summary>
public sealed class DatabaseHealthCheck(AppDbContext db) : IHealthCheck
{
    /// <summary>Tag used to select this check for the readiness endpoint.</summary>
    public const string ReadyTag = "ready";

    /// <inheritdoc />
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        // CanConnectAsync returns false (it does not throw) for connection failures.
        return await db.Database.CanConnectAsync(cancellationToken)
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy("Database unreachable.");
    }
}
