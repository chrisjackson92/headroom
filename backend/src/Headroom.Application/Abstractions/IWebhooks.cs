// SECURITY-CRITICAL: requires independent review
// Ports of the inbound webhook path (CON-002 §12, BLU-003 §5).
using Headroom.Domain.Common;

namespace Headroom.Application.Abstractions;

/// <summary>A webhook whose signature checked out.</summary>
/// <param name="BodySha256">Lowercase hex SHA-256 of the raw body, as signed.</param>
/// <param name="IssuedAt">The JWT <c>iat</c> (Unix seconds).</param>
public sealed record VerifiedWebhook(string BodySha256, long IssuedAt);

/// <summary>Proves that a webhook body came from the provider.</summary>
public interface IWebhookVerifier
{
    /// <summary>Verifies the <c>Plaid-Verification</c> JWT against the raw body.</summary>
    /// <param name="token">The header value; <c>null</c> or empty fails.</param>
    /// <param name="body">The raw request body, byte for byte.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The verified facts, or <c>null</c> for anything that is not provably genuine and fresh.</returns>
    /// <exception cref="Exceptions.ProviderUnavailableException">The provider's verification key could not be fetched.</exception>
    Task<VerifiedWebhook?> VerifyAsync(string? token, ReadOnlyMemory<byte> body, CancellationToken cancellationToken);
}

/// <summary>A connection found without knowing its user.</summary>
/// <param name="ConnectionId">Connection.</param>
/// <param name="UserId">Owner.</param>
public sealed record ConnectionOwner(Guid ConnectionId, Guid UserId);

/// <summary>
/// Finds who owns a provider item. A webhook arrives with no user, and the per-user query filter would hide every
/// row, so this is the one deliberate cross-user read: a single parameterized SELECT of two IDs. Everything after
/// it runs with the owner as the current user.
/// </summary>
public interface IConnectionDirectory
{
    /// <summary>Looks up a live connection by provider item ID.</summary>
    /// <param name="provider">Provider.</param>
    /// <param name="itemId">The provider's item ID.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The owner, or <c>null</c> when no non-disconnected connection has that item.</returns>
    Task<ConnectionOwner?> FindByItemAsync(ProviderCode provider, string itemId, CancellationToken cancellationToken);
}
