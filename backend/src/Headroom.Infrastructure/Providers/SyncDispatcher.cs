// In-process hand-off from the request to the sync worker (SPR-003-BE decision: no external queue in the MVP).
// A lost entry is harmless: the sync-connections job picks up every connection that is stale (T-041).
using System.Threading.Channels;
using Headroom.Application.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace Headroom.Infrastructure.Providers;

/// <summary>A queued sync request.</summary>
/// <param name="UserId">Owner.</param>
/// <param name="ConnectionId">Connection.</param>
public readonly record struct SyncRequest(Guid UserId, Guid ConnectionId);

/// <summary>Bounded in-memory queue with de-duplication of waiting entries.</summary>
public sealed class SyncDispatcher : ISyncDispatcher
{
    private const int Capacity = 256;

    private readonly Channel<SyncRequest> _channel = Channel.CreateBounded<SyncRequest>(
        new BoundedChannelOptions(Capacity) { FullMode = BoundedChannelFullMode.Wait, SingleReader = true });

    private readonly HashSet<Guid> _waiting = [];
    private readonly Lock _gate = new();

    /// <summary>Reader for the worker.</summary>
    public ChannelReader<SyncRequest> Reader => _channel.Reader;

    /// <inheritdoc />
    public bool TryEnqueue(Guid userId, Guid connectionId)
    {
        lock (_gate)
        {
            if (!_waiting.Add(connectionId))
            {
                return false;
            }

            if (_channel.Writer.TryWrite(new SyncRequest(userId, connectionId)))
            {
                return true;
            }

            _waiting.Remove(connectionId);
            return false;
        }
    }

    /// <summary>Called by the worker when it starts a request, so a new request for the same connection can queue again.</summary>
    /// <param name="connectionId">Connection.</param>
    public void MarkStarted(Guid connectionId)
    {
        lock (_gate)
        {
            _waiting.Remove(connectionId);
        }
    }
}

/// <summary>Registration of the sync queue.</summary>
public static class SyncDispatcherSetup
{
    /// <summary>Registers the in-process queue as a singleton behind <see cref="ISyncDispatcher"/>.</summary>
    /// <param name="services">Service collection.</param>
    /// <param name="runWorker">Also start the background worker that drains it.</param>
    /// <returns>The same collection.</returns>
    public static IServiceCollection AddSyncDispatcher(this IServiceCollection services, bool runWorker = true)
    {
        services.AddSingleton<SyncDispatcher>();
        services.AddSingleton<ISyncDispatcher>(sp => sp.GetRequiredService<SyncDispatcher>());
        if (runWorker)
        {
            services.AddHostedService<SyncWorker>();
        }

        return services;
    }
}
