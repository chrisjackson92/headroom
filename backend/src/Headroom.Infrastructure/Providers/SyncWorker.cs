// SECURITY-CRITICAL: requires independent review (runs work for a user outside an HTTP request)
// Drains the in-process sync dispatcher (SPR-003-BE). Each request runs in its own DI scope that is entered for
// exactly one user, so the normal per-user query filter applies (BLU-003 §4.4); no IgnoreQueryFilters.
// The request names the owner, but the service re-reads the connection through the filter, so a wrong pair simply
// finds nothing. Failures are logged and never stop the loop.
using Headroom.Application.Features.Connections;
using Headroom.Application.Jobs;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Headroom.Infrastructure.Providers;

/// <summary>Background worker that syncs the connections handed to <see cref="SyncDispatcher"/>.</summary>
public sealed partial class SyncWorker(SyncDispatcher dispatcher, IServiceScopeFactory scopes, ILogger<SyncWorker> logger) : BackgroundService
{
    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await foreach (var request in dispatcher.Reader.ReadAllAsync(stoppingToken))
            {
                dispatcher.MarkStarted(request.Key);
                await RunOneAsync(request, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Shutdown.
        }
    }

    private async Task RunOneAsync(SyncRequest request, CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            scope.ServiceProvider.GetRequiredService<JobUserContext>().Enter(request.UserId);
            if (request.WebhookEventId is { } eventId)
            {
                await scope.ServiceProvider.GetRequiredService<WebhookProcessor>().ProcessAsync(eventId, cancellationToken);
                return;
            }

            var summary = await scope.ServiceProvider.GetRequiredService<ConnectionSyncService>()
                .SyncAsync(request.ConnectionId, cancellationToken);
            LogDone(logger, request.ConnectionId, summary.Outcome, summary.Added, summary.Modified, summary.Removed);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            // Decision: the worker's root catch (GOV-004 §4). One bad connection must not stop the others.
            LogFailed(logger, ex, request.Key);
        }
    }

    [LoggerMessage(EventId = 5301, Level = LogLevel.Information, Message = "Sync of {ConnectionId}: {Outcome} (+{Added} ~{Modified} -{Removed})")]
    private static partial void LogDone(ILogger logger, Guid connectionId, SyncOutcome outcome, int added, int modified, int removed);

    [LoggerMessage(EventId = 5302, Level = LogLevel.Error, Message = "Sync worker failed for connection {ConnectionId}")]
    private static partial void LogFailed(ILogger logger, Exception exception, Guid connectionId);
}
