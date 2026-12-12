// Small ports the connection services need from the host (BLU-003 §5).
namespace Headroom.Application.Abstractions;

/// <summary>Hands a connection to the background sync worker. Fire-and-forget; the worker re-checks everything.</summary>
public interface ISyncDispatcher
{
    /// <summary>Queues a sync of one connection.</summary>
    /// <param name="userId">Owner.</param>
    /// <param name="connectionId">Connection.</param>
    /// <returns><c>true</c> when queued; <c>false</c> when the same connection is already waiting.</returns>
    bool TryEnqueue(Guid userId, Guid connectionId);

    /// <summary>Queues the processing of a stored webhook event.</summary>
    /// <param name="userId">Owner of the connection the event concerns.</param>
    /// <param name="webhookEventId">The <c>webhook_events</c> row.</param>
    /// <returns><c>true</c> when queued.</returns>
    bool TryEnqueueWebhook(Guid userId, Guid webhookEventId);
}

/// <summary>The public URL the provider calls with updates; <c>null</c> when none is configured (local development).</summary>
public interface IProviderWebhookUrl
{
    /// <summary>The URL, or <c>null</c>.</summary>
    string? Value { get; }
}

/// <summary>The time zone of a user, for "today" and for the user-local date of snapshots.</summary>
public interface IUserTimeZones
{
    /// <summary>Gets the user's zone; UTC when the stored ID is missing or unknown to this machine.</summary>
    /// <param name="userId">User.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The zone.</returns>
    Task<TimeZoneInfo> GetAsync(Guid userId, CancellationToken cancellationToken);
}
