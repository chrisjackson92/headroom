// SECURITY-CRITICAL: requires independent review
// Plaid adapter over Going.Plaid (BLU-003 §5). Reading guide:
//   Every call goes through CallAsync, which maps failures to the contract: ITEM_LOGIN_REQUIRED-class errors to
//   ProviderReauthRequiredException, everything else (network, 5xx, rate limit, resilience rejections) to
//   ProviderUnavailableException. Raw provider text is never copied into an exception message the client can see.
// Secrets: the access token travels only inside the request object of one call. The SDK logger is a null logger
// (see PlaidSetup) and only error TYPE/CODE/REQUEST ID are logged here, never a request or response body.
// The SDK has no CancellationToken support, so cancellation abandons the wait (WaitAsync) rather than the call.
// Paid refresh endpoints are never called (RES-001 §7.3).
using System.Net;
using System.Text.Json;
using Going.Plaid;
using Going.Plaid.Entity;
using Headroom.Application.Abstractions;
using Headroom.Application.Exceptions;
using Headroom.Domain.Common;
using Microsoft.Extensions.Logging;
using Polly.CircuitBreaker;

namespace Headroom.Infrastructure.Providers.Plaid;

/// <summary>Plaid implementation of <see cref="IAccountProvider"/> for one environment.</summary>
internal sealed partial class PlaidProvider(PlaidClient client, string environment, ILogger<PlaidProvider> logger) : IAccountProvider
{
    private const string ClientName = "Headroom";
    private const int SyncPageSize = 500;
    private const int InitialHistoryDays = 730; // PRJ-001 §5.1: up to 24 months
    private const string ItemNotFound = "ITEM_NOT_FOUND";

    private static readonly HashSet<string> ReauthCodes = new(StringComparer.Ordinal)
    {
        "ITEM_LOGIN_REQUIRED",
        "ITEM_LOCKED",
        "USER_PERMISSION_REVOKED",
    };

    private static readonly HashSet<string> InvalidTokenCodes = new(StringComparer.Ordinal)
    {
        "INVALID_PUBLIC_TOKEN",
        "INVALID_LINK_TOKEN",
    };

    /// <inheritdoc />
    public ProviderCode Code => ProviderCode.Plaid;

    /// <inheritdoc />
    public async Task<LinkSession> CreateLinkSessionAsync(LinkRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var body = new Going.Plaid.Link.LinkTokenCreateRequest
        {
            ClientName = ClientName,
            Language = Language.English,
            CountryCodes = [CountryCode.Us],
            User = new LinkTokenCreateRequestUser { ClientUserId = request.UserId.ToString("D") },
            Webhook = request.WebhookUrl,
        };
        if (request.UpdateCredential is { } credential)
        {
            body.AccessToken = credential.Secret; // update mode: no products, the Item already has them
        }
        else
        {
            body.Products = [Products.Transactions];
            body.Transactions = new LinkTokenTransactions { DaysRequested = InitialHistoryDays };
        }

        var response = await CallAsync("link_token_create", client.LinkTokenCreateAsync(body), cancellationToken);
        ThrowIfFailed("link_token_create", response);
        return new LinkSession(response.LinkToken, response.Expiration);
    }

    /// <inheritdoc />
    public async Task<LinkResult> CompleteLinkAsync(CompleteLinkRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var exchange = await CallAsync(
            "item_public_token_exchange",
            client.ItemPublicTokenExchangeAsync(new Going.Plaid.Item.ItemPublicTokenExchangeRequest { PublicToken = request.PublicToken }),
            cancellationToken);
        if (!exchange.IsSuccessStatusCode && InvalidTokenCodes.Contains(exchange.Error?.ErrorCode ?? string.Empty))
        {
            LogFailure(logger, "item_public_token_exchange", environment, exchange.Error?.ErrorType.ToString(), exchange.Error?.ErrorCode, exchange.RequestId);
            throw DomainValidationException.ForField("publicToken", "The bank connection expired. Start the connection again.");
        }

        ThrowIfFailed("item_public_token_exchange", exchange);

        // The new credential exists at Plaid from here on. If reading accounts fails, the caller never learns the
        // token, so revoke it rather than leave an orphaned Item that counts against the plan (RES-001 §1).
        var credential = new ProviderCredential(exchange.AccessToken);
        try
        {
            var accounts = await CallAsync(
                "accounts_get",
                client.AccountsGetAsync(new Going.Plaid.Accounts.AccountsGetRequest { AccessToken = credential.Secret }),
                cancellationToken);
            ThrowIfFailed("accounts_get", accounts);
            return new LinkResult(credential, exchange.ItemId, MapAccounts(accounts.Accounts));
        }
        catch (HeadroomException)
        {
            await TryRevokeAsync(credential);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<SyncBatch> SyncAsync(ProviderCredential credential, string? cursor, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(credential);
        var request = new Going.Plaid.Transactions.TransactionsSyncRequest
        {
            AccessToken = credential.Secret,
            Cursor = string.IsNullOrEmpty(cursor) ? null : cursor,
            Count = SyncPageSize,
            Options = new TransactionsSyncRequestOptions { IncludeOriginalDescription = true },
        };

        var response = await CallAsync("transactions_sync", client.TransactionsSyncAsync(request), cancellationToken);
        ThrowIfFailed("transactions_sync", response);
        return new SyncBatch(
            MapAccounts(response.Accounts),
            MapTransactions(response.Added),
            MapTransactions(response.Modified),
            [.. (response.Removed ?? []).Select(r => r.TransactionId).Where(id => !string.IsNullOrWhiteSpace(id))],
            string.IsNullOrEmpty(response.NextCursor) ? null : response.NextCursor,
            response.HasMore);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<HoldingSnapshot>> GetHoldingsAsync(ProviderCredential credential, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(credential);
        var response = await CallAsync(
            "investments_holdings_get",
            client.InvestmentsHoldingsGetAsync(new Going.Plaid.Investments.InvestmentsHoldingsGetRequest { AccessToken = credential.Secret }),
            cancellationToken);
        ThrowIfFailed("investments_holdings_get", response);

        var names = (response.Securities ?? []).Where(s => s.SecurityId is not null).ToDictionary(s => s.SecurityId, s => s.Name, StringComparer.Ordinal);
        return [.. (response.Holdings ?? []).Select(h => new HoldingSnapshot(
            h.AccountId,
            names.GetValueOrDefault(h.SecurityId) ?? "Unknown security",
            h.Quantity,
            decimal.Round(h.InstitutionValue, 2, MidpointRounding.AwayFromZero)))];
    }

    /// <inheritdoc />
    public async Task RevokeAsync(ProviderCredential credential, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(credential);
        var response = await CallAsync(
            "item_remove",
            client.ItemRemoveAsync(new Going.Plaid.Item.ItemRemoveRequest { AccessToken = credential.Secret }),
            cancellationToken);
        if (!response.IsSuccessStatusCode && response.Error?.ErrorCode == ItemNotFound)
        {
            return; // already removed: revoking twice is fine
        }

        ThrowIfFailed("item_remove", response);
    }

    private static IReadOnlyList<ProviderAccount> MapAccounts(IReadOnlyList<Account>? accounts) =>
        [.. (accounts ?? []).Select(PlaidMapper.ToAccount).OfType<ProviderAccount>()];

    private static IReadOnlyList<ProviderTransaction> MapTransactions(IReadOnlyList<Transaction>? transactions) =>
        [.. (transactions ?? []).Select(PlaidMapper.ToTransaction).OfType<ProviderTransaction>()];

    // Runs one SDK call, turning transport-level failures into ProviderUnavailableException.
    private async Task<T> CallAsync<T>(string operation, Task<T> call, CancellationToken cancellationToken)
        where T : ResponseBase
    {
        try
        {
            return await call.WaitAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or TimeoutException or BrokenCircuitException or JsonException
            || (ex is TaskCanceledException && !cancellationToken.IsCancellationRequested))
        {
            LogTransportFailure(logger, operation, environment, ex.GetType().Name);
            throw new ProviderUnavailableException("The bank connection service is unavailable. Try again later.", ex);
        }
    }

    private void ThrowIfFailed(string operation, ResponseBase response)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var error = response.Error;
        LogFailure(logger, operation, environment, error?.ErrorType.ToString(), error?.ErrorCode, response.RequestId);
        if (error?.ErrorCode is { } code && ReauthCodes.Contains(code))
        {
            throw new ProviderReauthRequiredException("The bank needs you to sign in again.");
        }

        throw new ProviderUnavailableException(
            response.StatusCode == HttpStatusCode.TooManyRequests
                ? "The bank connection service is busy. Try again later."
                : "The bank connection service is unavailable. Try again later.");
    }

    private async Task TryRevokeAsync(ProviderCredential credential)
    {
        try
        {
            await RevokeAsync(credential, CancellationToken.None);
        }
        catch (HeadroomException)
        {
            // Decision: best effort. The original failure is what the caller must see; the failed revoke was logged.
            LogOrphanedItem(logger, environment);
        }
    }

    [LoggerMessage(EventId = 5001, Level = LogLevel.Warning, Message = "Plaid {Operation} failed in {PlaidEnvironment}: type {ErrorType}, code {ErrorCode}, request {RequestId}")]
    private static partial void LogFailure(ILogger logger, string operation, string plaidEnvironment, string? errorType, string? errorCode, string? requestId);

    [LoggerMessage(EventId = 5002, Level = LogLevel.Warning, Message = "Plaid {Operation} in {PlaidEnvironment} failed in transit: {ExceptionType}")]
    private static partial void LogTransportFailure(ILogger logger, string operation, string plaidEnvironment, string exceptionType);

    [LoggerMessage(EventId = 5003, Level = LogLevel.Error, Message = "Could not revoke a just-created Plaid item in {PlaidEnvironment} after link failed; it may need manual removal")]
    private static partial void LogOrphanedItem(ILogger logger, string plaidEnvironment);
}
