// SECURITY-CRITICAL: requires independent review (decrypts the provider credential)
// Revokes a connection's credential at the provider (Plaid /item/remove). Used when a connection is removed and
// when the whole account is deleted (PRJ-001 §9 #12). A failure is logged, never thrown: the user's right to remove
// their data must not depend on the provider being up. Only the connection ID and exception type are logged.
using Headroom.Application.Abstractions;
using Headroom.Application.Exceptions;
using Headroom.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace Headroom.Application.Features.Connections;

/// <summary>Revokes credentials at their provider.</summary>
public sealed partial class ConnectionRevoker(
    IAccountProviderResolver providers, IEnvelopeEncryptor encryption, ILogger<ConnectionRevoker> logger)
{
    /// <summary>Revokes the connection's credential.</summary>
    /// <param name="connection">A connection that still holds its encrypted credential.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns><c>true</c> when the provider confirmed the revocation (or the item was already gone).</returns>
    public async Task<bool> TryRevokeAsync(Connection connection, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(connection);
        try
        {
            var secret = await encryption.DecryptAsync(
                new EncryptedSecret(connection.EncryptedCredential, connection.WrappedDataKey, connection.KeyVersion),
                ConnectionService.CredentialContext(connection.Id),
                cancellationToken);
            await providers.Resolve(connection.Provider, connection.Environment)
                .RevokeAsync(new ProviderCredential(secret), cancellationToken);
            return true;
        }
        catch (Exception ex) when (ex is HeadroomException or System.Security.Cryptography.CryptographicException)
        {
            LogRevokeFailed(logger, ex.GetType().Name, connection.Id);
            return false;
        }
    }

    [LoggerMessage(EventId = 5103, Level = LogLevel.Warning, Message = "Could not revoke connection {ConnectionId} at the provider ({ExceptionType}); it is removed locally anyway.")]
    private static partial void LogRevokeFailed(ILogger logger, string exceptionType, Guid connectionId);
}
