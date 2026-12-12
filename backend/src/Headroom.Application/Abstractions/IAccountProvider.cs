// SECURITY-CRITICAL: requires independent review
// The provider port (BLU-003 §5). Reading guide:
//   IAccountProviderResolver picks the adapter for (provider, environment); IAccountProvider is the adapter.
//   Normalization contract every adapter must honor: money is signed outflow NEGATIVE / inflow POSITIVE,
//   provider errors become ProviderReauthRequiredException / ProviderUnavailableException, and provider SDK
//   types never cross this boundary. A ProviderCredential is the plaintext access secret: it lives in memory
//   for one call and has a redacted ToString so it cannot be logged by accident.
using Headroom.Domain.Common;

namespace Headroom.Application.Abstractions;

/// <summary>The plaintext credential of one provider connection (a Plaid <c>access_token</c>). Never logged, never returned.</summary>
/// <param name="Secret">The secret.</param>
public sealed record ProviderCredential(string Secret)
{
    /// <summary>Redacted so string formatting cannot leak the secret.</summary>
    /// <returns>A fixed placeholder.</returns>
    public override string ToString() => "ProviderCredential [redacted]";
}

/// <summary>Input to <see cref="IAccountProvider.CreateLinkSessionAsync"/>.</summary>
/// <param name="UserId">Opaque, non-PII client user ID sent to the provider (the user's GUID).</param>
/// <param name="UpdateCredential">The connection's credential for Link update mode (re-authentication); <c>null</c> for a new link.</param>
/// <param name="WebhookUrl">Public URL the provider calls with updates.</param>
public sealed record LinkRequest(Guid UserId, ProviderCredential? UpdateCredential, string? WebhookUrl);

/// <summary>A short-lived Link session.</summary>
/// <param name="LinkToken">Token for the client-side Link flow. It is not a credential for the user's accounts.</param>
/// <param name="Expiration">When the token expires.</param>
public sealed record LinkSession(string LinkToken, DateTimeOffset Expiration);

/// <summary>Input to <see cref="IAccountProvider.CompleteLinkAsync"/>.</summary>
/// <param name="PublicToken">One-time token from the Link <c>onSuccess</c> callback.</param>
public sealed record CompleteLinkRequest(string PublicToken)
{
    /// <summary>Redacted so string formatting cannot leak the token.</summary>
    /// <returns>A fixed placeholder.</returns>
    public override string ToString() => "CompleteLinkRequest [redacted]";
}

/// <summary>An account as the provider reports it, already normalized.</summary>
/// <param name="ExternalAccountId">Provider account ID.</param>
/// <param name="Name">Display name.</param>
/// <param name="OfficialName">Institution's official name.</param>
/// <param name="Mask">Last four digits only.</param>
/// <param name="Type">Account type.</param>
/// <param name="Subtype">Provider subtype, e.g. <c>checking</c>.</param>
/// <param name="Classification">Asset or liability, derived from <paramref name="Type"/>.</param>
/// <param name="CurrentBalance">Current balance (liabilities: positive = owed).</param>
/// <param name="AvailableBalance">Available balance.</param>
/// <param name="CreditLimit">Credit limit.</param>
/// <param name="Currency">ISO 4217 code.</param>
public sealed record ProviderAccount(
    string ExternalAccountId,
    string Name,
    string? OfficialName,
    string? Mask,
    AccountType Type,
    string? Subtype,
    AccountClassification Classification,
    decimal? CurrentBalance,
    decimal? AvailableBalance,
    decimal? CreditLimit,
    string Currency);

/// <summary>A transaction as the provider reports it, already normalized: outflow negative, inflow positive.</summary>
/// <param name="ExternalId">Provider transaction ID.</param>
/// <param name="ExternalAccountId">Provider account ID.</param>
/// <param name="PendingExternalId">ID of the pending transaction this posted one replaces.</param>
/// <param name="IsPending">Not yet posted.</param>
/// <param name="PostedDate">Posting date (the pending date while pending).</param>
/// <param name="AuthorizedDate">Authorization date.</param>
/// <param name="Amount">Signed amount, never zero.</param>
/// <param name="Currency">ISO 4217 code.</param>
/// <param name="Description">Raw provider description.</param>
/// <param name="MerchantName">Cleaned merchant name.</param>
/// <param name="ProviderCategory">Provider category code, e.g. a Plaid personal-finance detailed code.</param>
public sealed record ProviderTransaction(
    string ExternalId,
    string ExternalAccountId,
    string? PendingExternalId,
    bool IsPending,
    DateOnly PostedDate,
    DateOnly? AuthorizedDate,
    decimal Amount,
    string Currency,
    string Description,
    string? MerchantName,
    string? ProviderCategory);

/// <summary>The result of exchanging a public token.</summary>
/// <param name="Credential">The new credential. Encrypt it before it touches storage.</param>
/// <param name="ExternalItemId">Provider item ID.</param>
/// <param name="Accounts">The accounts of the item.</param>
public sealed record LinkResult(ProviderCredential Credential, string ExternalItemId, IReadOnlyList<ProviderAccount> Accounts);

/// <summary>One page of incremental changes.</summary>
/// <param name="Accounts">Accounts with current balances.</param>
/// <param name="Added">New transactions.</param>
/// <param name="Modified">Changed transactions.</param>
/// <param name="RemovedExternalIds">IDs of deleted transactions.</param>
/// <param name="NextCursor">Cursor to continue from; <c>null</c> when the provider has none yet.</param>
/// <param name="HasMore">Another page follows.</param>
public sealed record SyncBatch(
    IReadOnlyList<ProviderAccount> Accounts,
    IReadOnlyList<ProviderTransaction> Added,
    IReadOnlyList<ProviderTransaction> Modified,
    IReadOnlyList<string> RemovedExternalIds,
    string? NextCursor,
    bool HasMore);

/// <summary>A position in an investment account.</summary>
/// <param name="ExternalAccountId">Provider account ID.</param>
/// <param name="SecurityName">Security name.</param>
/// <param name="Quantity">Units held.</param>
/// <param name="Value">Market value.</param>
public sealed record HoldingSnapshot(string ExternalAccountId, string SecurityName, decimal Quantity, decimal Value);

/// <summary>One aggregation provider in one environment (BLU-003 §5).</summary>
public interface IAccountProvider
{
    /// <summary>Which provider this is.</summary>
    ProviderCode Code { get; }

    /// <summary>Creates a Link token (new link, or update mode when <see cref="LinkRequest.UpdateCredential"/> is set).</summary>
    /// <param name="request">Request.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The session.</returns>
    /// <exception cref="Exceptions.ProviderUnavailableException">The provider is unreachable or failing.</exception>
    Task<LinkSession> CreateLinkSessionAsync(LinkRequest request, CancellationToken cancellationToken);

    /// <summary>Exchanges the public token for a credential and reads the item's accounts.</summary>
    /// <param name="request">Request.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Credential, item ID and accounts.</returns>
    /// <exception cref="Exceptions.DomainValidationException">The public token is invalid or expired.</exception>
    /// <exception cref="Exceptions.ProviderUnavailableException">The provider is unreachable or failing.</exception>
    Task<LinkResult> CompleteLinkAsync(CompleteLinkRequest request, CancellationToken cancellationToken);

    /// <summary>Fetches one page of changes after <paramref name="cursor"/>.</summary>
    /// <param name="credential">The decrypted credential.</param>
    /// <param name="cursor">Cursor from the previous page; <c>null</c> for the first sync.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The page.</returns>
    /// <exception cref="Exceptions.ProviderReauthRequiredException">The user must re-authenticate.</exception>
    /// <exception cref="Exceptions.ProviderUnavailableException">The provider is unreachable or failing.</exception>
    Task<SyncBatch> SyncAsync(ProviderCredential credential, string? cursor, CancellationToken cancellationToken);

    /// <summary>Reads investment holdings. Providers without them return an empty list.</summary>
    /// <param name="credential">The decrypted credential.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Holdings.</returns>
    Task<IReadOnlyList<HoldingSnapshot>> GetHoldingsAsync(ProviderCredential credential, CancellationToken cancellationToken);

    /// <summary>Revokes the credential at the provider (Plaid <c>/item/remove</c>). Revoking an already-removed item succeeds.</summary>
    /// <param name="credential">The decrypted credential.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task.</returns>
    Task RevokeAsync(ProviderCredential credential, CancellationToken cancellationToken);
}

/// <summary>Selects the adapter for a provider and environment.</summary>
public interface IAccountProviderResolver
{
    /// <summary>Resolves the adapter.</summary>
    /// <param name="provider">Provider.</param>
    /// <param name="environment">Environment.</param>
    /// <returns>The adapter.</returns>
    /// <exception cref="Exceptions.ForbiddenException"><c>real_linking_disabled</c>: the production environment is not configured.</exception>
    IAccountProvider Resolve(ProviderCode provider, ProviderEnvironment environment);
}
