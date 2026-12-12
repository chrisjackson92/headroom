// SECURITY-CRITICAL: requires independent review
// Connections (CON-002 §3, BLU-003 §5). Three rules live here:
//   1. Real linking: environment=production needs the allowlist flag AND MFA, checked on every call (CON-001 §2.5).
//   2. The provider credential is encrypted before it touches the context (AAD = connection id) and is never
//      returned, logged, or held longer than one call.
//   3. A second live connection to the same institution is refused before and after the token exchange.
using System.Text;
using Headroom.Application.Abstractions;
using Headroom.Application.Exceptions;
using Headroom.Application.Features.Accounts;
using Headroom.Application.Features.Security;
using Headroom.Domain.Common;
using Headroom.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Headroom.Application.Features.Connections;

/// <summary>The signed-in user's provider connections.</summary>
public sealed partial class ConnectionService(
    IAppDbContext db,
    ICurrentUser currentUser,
    IUserAccounts users,
    IAccountProviderResolver providers,
    IEnvelopeEncryptor encryption,
    IProviderWebhookUrl webhook,
    ISyncDispatcher queue,
    DuplicateConnectionGuard duplicates,
    IdempotencyService idempotency,
    AuditLog audit,
    TimeProvider time,
    ILogger<ConnectionService> logger)
{
    private const string ExchangePath = "/api/connections/exchange";

    private Guid UserId => currentUser.UserId
        ?? throw new InvalidOperationException("Connection operations need a signed-in user.");

    /// <summary>The associated data that binds a credential to its connection row.</summary>
    /// <param name="connectionId">Connection ID.</param>
    /// <returns>The AAD bytes.</returns>
    public static byte[] CredentialContext(Guid connectionId) => Encoding.UTF8.GetBytes($"connection:{connectionId:N}");

    /// <summary>All connections, newest first, with their accounts.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The connections.</returns>
    public async Task<IReadOnlyList<ConnectionDto>> ListAsync(CancellationToken cancellationToken)
    {
        var connections = await db.Connections.AsNoTracking().OrderByDescending(c => c.CreatedAt).ToListAsync(cancellationToken);
        var accounts = await db.Accounts.AsNoTracking()
            .Where(a => a.ConnectionId != null)
            .OrderBy(a => a.Name)
            .ToListAsync(cancellationToken);
        var byConnection = accounts.ToLookup(a => a.ConnectionId!.Value);
        return connections.Select(c => ToDto(c, byConnection[c.Id])).ToList();
    }

    /// <summary>Creates a Link token; with a connection ID it is an update-mode token for re-authentication.</summary>
    /// <param name="request">Validated request.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The token.</returns>
    public async Task<LinkTokenDto> CreateLinkTokenAsync(LinkTokenRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        await EnsureMayLinkAsync(request.Environment, cancellationToken);

        ProviderCredential? update = null;
        if (request.ConnectionId is { } connectionId)
        {
            var connection = await FindAsync(connectionId, cancellationToken);
            if (connection.Environment != request.Environment || connection.Status == ConnectionStatus.Disconnected)
            {
                throw DomainValidationException.ForField("connectionId", "This connection cannot be re-authenticated.");
            }

            update = await DecryptAsync(connection, cancellationToken);
        }

        var provider = providers.Resolve(ProviderCode.Plaid, request.Environment);
        var session = await provider.CreateLinkSessionAsync(new LinkRequest(UserId, update, webhook.Value), cancellationToken);
        return new LinkTokenDto(session.LinkToken, session.Expiration);
    }

    /// <summary>Exchanges the public token and stores the new connection. Replays of the same key return the first answer.</summary>
    /// <param name="idempotencyKey">Client key.</param>
    /// <param name="request">Validated request.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The new connection.</returns>
    public Task<ConnectionDto> ExchangeAsync(Guid idempotencyKey, ExchangeRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        // The public token is single use and sensitive; the hash covers the fields that identify the request, not the token text.
        var hash = IdempotencyService.HashRequest("POST", ExchangePath, new
        {
            request.Provider,
            request.Environment,
            request.InstitutionId,
            request.InstitutionName,
            PublicTokenHash = Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(request.PublicToken))),
        });
        return idempotency.ExecuteAsync(
            idempotencyKey, hash, StatusCodes.Created, () => ExchangeCoreAsync(request, cancellationToken), cancellationToken);
    }

    /// <summary>Queues a sync.</summary>
    /// <param name="id">Connection ID.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task.</returns>
    /// <exception cref="ConflictException">The connection cannot sync (disconnected, or it needs re-authentication).</exception>
    public async Task QueueSyncAsync(Guid id, CancellationToken cancellationToken)
    {
        var connection = await FindAsync(id, cancellationToken);
        switch (connection.Status)
        {
            case ConnectionStatus.Disconnected:
                throw new ConflictException("This connection is disconnected.");
            case ConnectionStatus.ReauthRequired:
                throw new ConflictException("This connection needs to be reconnected first.", ErrorCodes.ConnectionReauthRequired);
            default:
                queue.TryEnqueue(UserId, connection.Id);
                break;
        }
    }

    /// <summary>Marks a connection active after Link update mode succeeded, and queues a sync.</summary>
    /// <param name="id">Connection ID.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task.</returns>
    public async Task MarkReconnectedAsync(Guid id, CancellationToken cancellationToken)
    {
        var connection = await db.Connections.FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
            ?? throw new NotFoundException("Connection not found.");
        if (connection.Status == ConnectionStatus.Disconnected)
        {
            throw new NotFoundException("Connection not found.");
        }

        connection.Status = ConnectionStatus.Active;
        connection.StatusDetail = null;
        await db.SaveChangesAsync(cancellationToken);
        queue.TryEnqueue(UserId, connection.Id);
    }

    /// <summary>Revokes the connection at the provider and removes or keeps its data.</summary>
    /// <param name="id">Connection ID.</param>
    /// <param name="mode">What happens to the data.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task.</returns>
    public async Task DisconnectAsync(Guid id, DisconnectMode mode, CancellationToken cancellationToken)
    {
        var connection = await db.Connections.FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
            ?? throw new NotFoundException("Connection not found.");

        if (connection.Status != ConnectionStatus.Disconnected)
        {
            await RevokeAsync(connection, cancellationToken);
        }

        if (mode == DisconnectMode.DeleteData)
        {
            await DeleteDataAsync(connection, cancellationToken);
        }
        else
        {
            // Nothing may be able to decrypt a revoked credential; the row keeps only what history needs.
            connection.EncryptedCredential = [];
            connection.WrappedDataKey = [];
            connection.Status = ConnectionStatus.Disconnected;
            connection.StatusDetail = null;
            connection.SyncCursor = null;
        }

        audit.Success(AuditEventType.ConnectionRemoved, UserId, detail: new { connection_id = id, mode = mode.ToString() });
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Maps a connection and its accounts to the API shape.</summary>
    /// <param name="connection">Connection.</param>
    /// <param name="accounts">Its accounts.</param>
    /// <returns>The DTO.</returns>
    public static ConnectionDto ToDto(Connection connection, IEnumerable<Account> accounts)
    {
        ArgumentNullException.ThrowIfNull(connection);
        ArgumentNullException.ThrowIfNull(accounts);
        return new ConnectionDto(
            connection.Id,
            connection.Provider switch
            {
                ProviderCode.SimpleFin => ConnectionProvider.Simplefin,
                ProviderCode.Schwab => ConnectionProvider.Schwab,
                _ => ConnectionProvider.Plaid,
            },
            connection.Environment,
            connection.InstitutionName,
            connection.Status,
            StatusMessage(connection.Status),
            connection.LastSyncedAt,
            connection.ConsentExpiresAt,
            accounts.Select(a => new AccountSummaryDto(a.Id, a.Name, a.Mask, a.Type, a.Subtype)).ToList());
    }

    private static string? StatusMessage(ConnectionStatus status) => status switch
    {
        ConnectionStatus.ReauthRequired => "Sign in to your bank again to keep this connection syncing.",
        ConnectionStatus.Error => "The last sync did not finish. We will try again.",
        ConnectionStatus.Disconnected => "This connection was removed.",
        _ => null,
    };

    private async Task<ConnectionDto> ExchangeCoreAsync(ExchangeRequest request, CancellationToken cancellationToken)
    {
        await EnsureMayLinkAsync(request.Environment, cancellationToken);
        var provider = providers.Resolve(ProviderCode.Plaid, request.Environment);
        await duplicates.EnsureNotLinkedAsync(ProviderCode.Plaid, request.Environment, request.InstitutionId, cancellationToken);

        var link = await provider.CompleteLinkAsync(new CompleteLinkRequest(request.PublicToken), cancellationToken);

        var id = Guid.CreateVersion7();
        Connection connection;
        List<Account> accounts;
        try
        {
            var secret = await encryption.EncryptAsync(link.Credential.Secret, CredentialContext(id), cancellationToken);
            connection = new Connection
            {
                Id = id,
                UserId = UserId,
                Provider = ProviderCode.Plaid,
                Environment = request.Environment,
                ExternalItemId = link.ExternalItemId,
                InstitutionId = request.InstitutionId,
                InstitutionName = request.InstitutionName.Trim(),
                EncryptedCredential = secret.Ciphertext,
                WrappedDataKey = secret.WrappedDataKey,
                KeyVersion = secret.KeyVersion,
                Status = ConnectionStatus.Active,
            };
            var now = time.GetUtcNow();
            accounts = link.Accounts.Select(a => NewAccount(connection, a, now)).ToList();
        }
        catch
        {
            await RevokeQuietlyAsync(provider, link.Credential, cancellationToken);
            throw;
        }

        db.Connections.Add(connection);
        db.Accounts.AddRange(accounts);
        audit.Success(AuditEventType.ConnectionLinked, UserId, detail: new { connection_id = id, environment = request.Environment.ToString() });
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (DuplicateConnectionGuard.IsDuplicateViolation(ex))
        {
            // Lost a race with a parallel link: the Item we just created at the provider is surplus.
            db.Accounts.RemoveRange(accounts);
            db.Connections.Remove(connection);
            await RevokeQuietlyAsync(provider, link.Credential, cancellationToken);
            throw DuplicateConnectionGuard.Duplicate();
        }

        queue.TryEnqueue(UserId, id);
        return ToDto(connection, accounts);
    }

    private static Account NewAccount(Connection connection, ProviderAccount a, DateTimeOffset now) => new()
    {
        Id = Guid.CreateVersion7(),
        UserId = connection.UserId,
        ConnectionId = connection.Id,
        ExternalAccountId = a.ExternalAccountId,
        Name = a.Name,
        OfficialName = a.OfficialName,
        Mask = a.Mask,
        Type = a.Type,
        Subtype = a.Subtype,
        Classification = a.Classification,
        Currency = a.Currency,
        CurrentBalance = a.CurrentBalance,
        AvailableBalance = a.AvailableBalance,
        CreditLimit = a.CreditLimit,
        BalanceAsOf = a.CurrentBalance is null ? null : now,
        IncludeInBudget = a.Type != AccountType.Investment,
    };

    // SECURITY-CRITICAL: the production gate (CON-001 §2.5). Sandbox is open to every signed-in user.
    private async Task EnsureMayLinkAsync(ProviderEnvironment environment, CancellationToken cancellationToken)
    {
        if (environment != ProviderEnvironment.Production)
        {
            return;
        }

        var user = await users.FindByIdAsync(UserId, cancellationToken)
            ?? throw new InvalidOperationException("The signed-in user no longer exists.");
        if (!user.RealLinkingEnabled)
        {
            throw new ForbiddenException("Linking real accounts is not enabled for this account.", ErrorCodes.RealLinkingDisabled);
        }

        if (!user.MfaEnabled)
        {
            throw new ForbiddenException("Turn on two-factor authentication before linking real accounts.", ErrorCodes.MfaRequiredForAction);
        }
    }

    private async Task<Connection> FindAsync(Guid id, CancellationToken cancellationToken) =>
        await db.Connections.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
            ?? throw new NotFoundException("Connection not found.");

    private async Task<ProviderCredential> DecryptAsync(Connection connection, CancellationToken cancellationToken)
    {
        var secret = await encryption.DecryptAsync(
            new EncryptedSecret(connection.EncryptedCredential, connection.WrappedDataKey, connection.KeyVersion),
            CredentialContext(connection.Id),
            cancellationToken);
        return new ProviderCredential(secret);
    }

    private async Task RevokeAsync(Connection connection, CancellationToken cancellationToken)
    {
        // A revoke failure must not leave the user unable to remove a connection, but it must not be silent either.
        try
        {
            var credential = await DecryptAsync(connection, cancellationToken);
            await providers.Resolve(connection.Provider, connection.Environment).RevokeAsync(credential, cancellationToken);
        }
        catch (Exception ex) when (ex is HeadroomException or System.Security.Cryptography.CryptographicException)
        {
            LogRevokeFailed(logger, ex, connection.Id);
        }
    }

    private async Task RevokeQuietlyAsync(IAccountProvider provider, ProviderCredential credential, CancellationToken cancellationToken)
    {
        try
        {
            await provider.RevokeAsync(credential, cancellationToken);
        }
        catch (HeadroomException ex)
        {
            LogUnusedItem(logger, ex);
        }
    }

    private async Task DeleteDataAsync(Connection connection, CancellationToken cancellationToken)
    {
        var accountIds = await db.Accounts.Where(a => a.ConnectionId == connection.Id).Select(a => a.Id).ToListAsync(cancellationToken);
        await db.Transactions.Where(t => accountIds.Contains(t.AccountId)).ExecuteDeleteAsync(cancellationToken);
        await db.AccountBalanceSnapshots.Where(s => accountIds.Contains(s.AccountId)).ExecuteDeleteAsync(cancellationToken);
        await db.Accounts.Where(a => a.ConnectionId == connection.Id).ExecuteDeleteAsync(cancellationToken);
        db.Connections.Remove(connection);
    }

    [LoggerMessage(EventId = 5101, Level = LogLevel.Warning, Message = "Could not revoke connection {ConnectionId} at the provider; it is removed locally anyway.")]
    private static partial void LogRevokeFailed(ILogger logger, Exception exception, Guid connectionId);

    [LoggerMessage(EventId = 5102, Level = LogLevel.Warning, Message = "Could not revoke an unused provider item.")]
    private static partial void LogUnusedItem(ILogger logger, Exception exception);
}

/// <summary>HTTP status codes that the stored idempotent answers carry (the Application layer has no ASP.NET reference).</summary>
internal static class StatusCodes
{
    public const short Created = 201;
}
