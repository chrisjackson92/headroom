// Request and response bodies of /api/connections (CON-002 §3). Provider tokens never appear here.
using Headroom.Application.Common;
using Headroom.Application.Features.Accounts;
using Headroom.Domain.Common;

namespace Headroom.Application.Features.Connections;

/// <summary>Providers the client may link (CON-002 §3: Plaid only in the MVP).</summary>
public enum LinkProvider
{
    /// <summary>Plaid.</summary>
    Plaid,
}

/// <summary>Providers a connection can come from (CON-002 §3 <c>ConnectionDto.provider</c>).</summary>
public enum ConnectionProvider
{
    /// <summary>Plaid.</summary>
    Plaid,

    /// <summary>SimpleFIN Bridge (V2).</summary>
    Simplefin,

    /// <summary>Charles Schwab (V2).</summary>
    Schwab,
}

/// <summary>What happens to the data when a connection is removed.</summary>
public enum DisconnectMode
{
    /// <summary>Revoke at the provider; keep accounts and transactions (default).</summary>
    KeepHistory,

    /// <summary>Revoke at the provider and delete the connection's accounts and transactions.</summary>
    DeleteData,
}

/// <summary>Body of <c>POST /api/connections/link-token</c>.</summary>
/// <param name="Provider">Provider.</param>
/// <param name="Environment">Provider environment; <c>production</c> needs real linking.</param>
/// <param name="ConnectionId">Present for Link update mode (re-authentication) of that connection.</param>
public sealed record LinkTokenRequest(
    LinkProvider Provider,
    ProviderEnvironment Environment,
    [property: OptionalField] Guid? ConnectionId = null);

/// <summary>Response of <c>POST /api/connections/link-token</c>.</summary>
/// <param name="LinkToken">Short-lived token for Plaid Link. It is not a credential for the user's accounts.</param>
/// <param name="Expiration">When the link token expires.</param>
public sealed record LinkTokenDto(string LinkToken, DateTimeOffset Expiration);

/// <summary>Body of <c>POST /api/connections/exchange</c>.</summary>
/// <param name="Provider">Provider.</param>
/// <param name="Environment">Provider environment.</param>
/// <param name="PublicToken">One-time public token from Link <c>onSuccess</c>.</param>
/// <param name="InstitutionId">Institution ID from the Link metadata.</param>
/// <param name="InstitutionName">Institution name from the Link metadata.</param>
public sealed record ExchangeRequest(
    LinkProvider Provider,
    ProviderEnvironment Environment,
    string PublicToken,
    string InstitutionId,
    string InstitutionName);

/// <summary>A linked institution (CON-002 §3 <c>ConnectionDto</c>).</summary>
/// <param name="Id">Connection ID.</param>
/// <param name="Provider">Provider.</param>
/// <param name="Environment">Provider environment.</param>
/// <param name="InstitutionName">Institution display name.</param>
/// <param name="Status">Lifecycle state.</param>
/// <param name="StatusMessage">User-safe text, never raw provider output.</param>
/// <param name="LastSyncedAt">Last successful sync.</param>
/// <param name="ConsentExpiresAt">When the provider consent expires.</param>
/// <param name="Accounts">Accounts of this connection.</param>
public sealed record ConnectionDto(
    Guid Id,
    ConnectionProvider Provider,
    ProviderEnvironment Environment,
    string InstitutionName,
    ConnectionStatus Status,
    string? StatusMessage,
    DateTimeOffset? LastSyncedAt,
    DateTimeOffset? ConsentExpiresAt,
    IReadOnlyList<AccountSummaryDto> Accounts);
