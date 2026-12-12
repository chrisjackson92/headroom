// The two scheduled jobs of SPR-003-BE (BLU-003 §8). Both are idempotent: running twice leaves the same state.
using Headroom.Application.Abstractions;
using Headroom.Application.Features.Accounts;
using Headroom.Application.Features.Connections;
using Headroom.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Headroom.Application.Jobs;

/// <summary>Stores one balance row per account and user-local date (<c>snapshot-balances</c>).</summary>
public sealed class SnapshotBalancesJob(UserBatchProcessor batches) : IJob
{
    /// <summary>CLI name.</summary>
    public const string Name = "snapshot-balances";

    /// <inheritdoc />
    public Task<JobResult> ExecuteAsync(CancellationToken cancellationToken) =>
        batches.ForEachUserAsync(
            Name,
            (services, _, token) => services.GetRequiredService<BalanceSnapshotService>().SnapshotTodayAsync(token),
            cancellationToken);
}

/// <summary>Syncs every healthy connection that has not synced for six hours (<c>sync-connections</c>).</summary>
public sealed partial class SyncConnectionsJob(UserBatchProcessor batches, TimeProvider time, ILogger<SyncConnectionsJob> logger) : IJob
{
    /// <summary>CLI name.</summary>
    public const string Name = "sync-connections";

    /// <summary>How long a connection may go without a sync before this job picks it up.</summary>
    public static readonly TimeSpan StaleAfter = TimeSpan.FromHours(6);

    /// <inheritdoc />
    public Task<JobResult> ExecuteAsync(CancellationToken cancellationToken) =>
        batches.ForEachUserAsync(Name, SyncUserAsync, cancellationToken);

    private async Task SyncUserAsync(IServiceProvider services, Guid userId, CancellationToken cancellationToken)
    {
        var db = services.GetRequiredService<IAppDbContext>();
        var staleBefore = time.GetUtcNow() - StaleAfter;
        var due = await db.Connections.AsNoTracking()
            .Where(c => (c.Status == ConnectionStatus.Active || c.Status == ConnectionStatus.Error)
                && (c.LastSyncedAt == null || c.LastSyncedAt < staleBefore))
            .Select(c => c.Id)
            .ToListAsync(cancellationToken);

        var sync = services.GetRequiredService<ConnectionSyncService>();
        foreach (var connectionId in due)
        {
            try
            {
                await sync.SyncAsync(connectionId, cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Decision: one bad connection must not stop the user's other connections (GOV-004 §4).
                LogConnectionFailed(logger, ex, connectionId, userId);
            }
        }
    }

    [LoggerMessage(EventId = 2101, Level = LogLevel.Error, Message = "Scheduled sync of connection {ConnectionId} (user {UserId}) failed")]
    private static partial void LogConnectionFailed(ILogger logger, Exception exception, Guid connectionId, Guid userId);
}
