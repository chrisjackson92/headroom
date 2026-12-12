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
}

/// <summary>The public URL the provider calls with updates; <c>null</c> when none is configured (local development).</summary>
public interface IProviderWebhookUrl
{
    /// <summary>The URL, or <c>null</c>.</summary>
    string? Value { get; }
}
