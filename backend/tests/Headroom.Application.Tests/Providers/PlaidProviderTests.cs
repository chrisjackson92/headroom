// SECURITY-CRITICAL: requires independent review
// PlaidProvider against canned Plaid HTTP answers (no network): request shape, response mapping, error mapping,
// orphan revocation, and proof that neither the access token nor the public token reaches any log.
using System.Net;
using System.Text;
using System.Text.Json;
using Going.Plaid;
using Headroom.Application.Abstractions;
using Headroom.Application.Exceptions;
using Headroom.Application.Tests.TestSupport;
using Headroom.Domain.Common;
using Headroom.Infrastructure.Providers.Plaid;
using Microsoft.Extensions.Logging.Abstractions;

namespace Headroom.Application.Tests.Providers;

/// <summary>Tests of <see cref="PlaidProvider"/> over a stubbed HTTP transport.</summary>
public sealed class PlaidProviderTests : IDisposable
{
    private const string AccessToken = "access-sandbox-0a1b2c3d-secret";
    private const string PublicToken = "public-sandbox-9z8y7x-secret";

    private const string AccountsJson =
        """
        {"accounts":[
          {"account_id":"acc-checking","name":"Plaid Checking","official_name":"Plaid Gold","mask":"0000","type":"depository","subtype":"checking","balances":{"available":100,"current":110.004,"limit":null,"iso_currency_code":"USD"}},
          {"account_id":"acc-card","name":"Plaid Credit Card","mask":"3333","type":"credit","subtype":"credit card","balances":{"available":null,"current":410,"limit":2000,"iso_currency_code":"USD"}}
        ],"item":{"item_id":"item-1"},"request_id":"req-accounts"}
        """;

    private readonly CapturingLoggerProvider _logs = new();
    private readonly StubHandler _http = new();
    private readonly PlaidProvider _provider;

    /// <summary>Creates the provider over the stub transport.</summary>
    public PlaidProviderTests()
    {
        var client = new PlaidClient(
            Going.Plaid.Environment.Sandbox, "client-id", "client-secret", null, new StubFactory(_http), NullLogger<PlaidClient>.Instance, ApiVersion.v20200914);
        _provider = new PlaidProvider(client, "sandbox", _logs.CreateLogger<PlaidProvider>());
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    /// <inheritdoc />
    public void Dispose() => _http.Dispose();

    /// <summary>A new link asks for transactions with 24 months of history and the webhook URL; no access token is sent.</summary>
    /// <returns>A task.</returns>
    [Fact]
    public async Task NewLinkRequestsTransactionsAndWebhook()
    {
        var userId = Guid.NewGuid();
        _http.On("/link/token/create", HttpStatusCode.OK, """{"link_token":"link-sandbox-1","expiration":"2026-12-12T10:00:00Z","request_id":"r"}""");

        var session = await _provider.CreateLinkSessionAsync(new LinkRequest(userId, null, "https://headroom.test/api/webhooks/plaid"), Token);

        session.LinkToken.ShouldBe("link-sandbox-1");
        session.Expiration.ShouldBe(new DateTimeOffset(2026, 12, 12, 10, 0, 0, TimeSpan.Zero));
        var body = _http.BodyOf("/link/token/create");
        body.GetProperty("user").GetProperty("client_user_id").GetString().ShouldBe(userId.ToString("D"));
        body.GetProperty("products").EnumerateArray().Select(p => p.GetString()).ShouldBe(["transactions"]);
        body.GetProperty("webhook").GetString().ShouldBe("https://headroom.test/api/webhooks/plaid");
        body.GetProperty("transactions").GetProperty("days_requested").GetInt32().ShouldBe(730);
        body.TryGetProperty("access_token", out var token).ShouldBeFalse(token.ToString());
    }

    /// <summary>Update mode sends the access token and no products.</summary>
    /// <returns>A task.</returns>
    [Fact]
    public async Task UpdateModeSendsTheAccessTokenAndNoProducts()
    {
        _http.On("/link/token/create", HttpStatusCode.OK, """{"link_token":"link-sandbox-2","expiration":"2026-12-12T10:00:00Z","request_id":"r"}""");

        await _provider.CreateLinkSessionAsync(new LinkRequest(Guid.NewGuid(), new ProviderCredential(AccessToken), null), Token);

        var body = _http.BodyOf("/link/token/create");
        body.GetProperty("access_token").GetString().ShouldBe(AccessToken);
        body.TryGetProperty("products", out var products).ShouldBeFalse(products.ToString());
    }

    /// <summary>Exchange then accounts: the credential, item and normalized accounts come back.</summary>
    /// <returns>A task.</returns>
    [Fact]
    public async Task CompleteLinkReturnsCredentialItemAndAccounts()
    {
        _http.On("/item/public_token/exchange", HttpStatusCode.OK, $$"""{"access_token":"{{AccessToken}}","item_id":"item-1","request_id":"r"}""");
        _http.On("/accounts/get", HttpStatusCode.OK, AccountsJson);

        var result = await _provider.CompleteLinkAsync(new CompleteLinkRequest(PublicToken), Token);

        result.Credential.Secret.ShouldBe(AccessToken);
        result.ExternalItemId.ShouldBe("item-1");
        result.Accounts.Select(a => a.ExternalAccountId).ShouldBe(["acc-checking", "acc-card"]);
        result.Accounts[0].CurrentBalance.ShouldBe(110.00m);
        result.Accounts[1].Classification.ShouldBe(AccountClassification.Liability);
        result.Accounts[1].CurrentBalance.ShouldBe(410m);
        _http.BodyOf("/accounts/get").GetProperty("access_token").GetString().ShouldBe(AccessToken);
        result.Credential.ToString().ShouldNotContain(AccessToken);
    }

    /// <summary>An invalid or expired public token is a 422 on <c>publicToken</c>, not a provider outage.</summary>
    /// <returns>A task.</returns>
    [Fact]
    public async Task InvalidPublicTokenIsAValidationError()
    {
        _http.On("/item/public_token/exchange", HttpStatusCode.BadRequest, ErrorJson("INVALID_REQUEST", "INVALID_PUBLIC_TOKEN"));

        var failure = await Should.ThrowAsync<DomainValidationException>(() => _provider.CompleteLinkAsync(new CompleteLinkRequest(PublicToken), Token));

        failure.Errors.ShouldContainKey("publicToken");
    }

    /// <summary>If reading accounts fails after the exchange, the new Item is removed so it does not burn a plan slot.</summary>
    /// <returns>A task.</returns>
    [Fact]
    public async Task FailureAfterExchangeRevokesTheNewItem()
    {
        _http.On("/item/public_token/exchange", HttpStatusCode.OK, $$"""{"access_token":"{{AccessToken}}","item_id":"item-1","request_id":"r"}""");
        _http.On("/accounts/get", HttpStatusCode.InternalServerError, ErrorJson("API_ERROR", "INTERNAL_SERVER_ERROR"));
        _http.On("/item/remove", HttpStatusCode.OK, """{"request_id":"r"}""");

        await Should.ThrowAsync<ProviderUnavailableException>(() => _provider.CompleteLinkAsync(new CompleteLinkRequest(PublicToken), Token));

        _http.BodyOf("/item/remove").GetProperty("access_token").GetString().ShouldBe(AccessToken);
    }

    /// <summary>A sync page maps added, modified and removed with the sign flip, and the cursor.</summary>
    /// <returns>A task.</returns>
    [Fact]
    public async Task SyncMapsPagesWithSignFlip()
    {
        _http.On("/transactions/sync", HttpStatusCode.OK, SyncJson(cursor: "cursor-1", hasMore: true));

        var batch = await _provider.SyncAsync(new ProviderCredential(AccessToken), null, Token);

        batch.NextCursor.ShouldBe("cursor-1");
        batch.HasMore.ShouldBeTrue();
        batch.Accounts.ShouldHaveSingleItem().ExternalAccountId.ShouldBe("acc-checking");
        batch.Added.Select(t => (t.ExternalId, t.Amount)).ShouldBe([("t-debit", -12.50m), ("t-pay", 2000m)]);
        batch.Modified.ShouldHaveSingleItem().Amount.ShouldBe(25m);
        batch.RemovedExternalIds.ShouldBe(["t-gone"]);
        var request = _http.BodyOf("/transactions/sync");
        request.GetProperty("access_token").GetString().ShouldBe(AccessToken);
        request.GetProperty("count").GetInt32().ShouldBe(500);
        request.TryGetProperty("cursor", out _).ShouldBeFalse();
    }

    /// <summary>A cursor is sent back; an empty next cursor (data not ready) is reported as none.</summary>
    /// <returns>A task.</returns>
    [Fact]
    public async Task SyncSendsTheCursorAndTreatsEmptyNextCursorAsNone()
    {
        _http.On("/transactions/sync", HttpStatusCode.OK, SyncJson(cursor: string.Empty, hasMore: false, empty: true));

        var batch = await _provider.SyncAsync(new ProviderCredential(AccessToken), "cursor-0", Token);

        batch.NextCursor.ShouldBeNull();
        batch.Added.ShouldBeEmpty();
        _http.BodyOf("/transactions/sync").GetProperty("cursor").GetString().ShouldBe("cursor-0");
    }

    /// <summary><c>ITEM_LOGIN_REQUIRED</c> becomes the re-authentication exception.</summary>
    /// <returns>A task.</returns>
    [Fact]
    public async Task LoginRequiredMapsToReauth()
    {
        _http.On("/transactions/sync", HttpStatusCode.BadRequest, ErrorJson("ITEM_ERROR", "ITEM_LOGIN_REQUIRED"));

        await Should.ThrowAsync<ProviderReauthRequiredException>(() => _provider.SyncAsync(new ProviderCredential(AccessToken), null, Token));
    }

    /// <summary>Server errors, rate limits and transport failures become <c>provider_unavailable</c>.</summary>
    /// <returns>A task.</returns>
    [Fact]
    public async Task OutagesMapToProviderUnavailable()
    {
        var credential = new ProviderCredential(AccessToken);

        _http.On("/transactions/sync", HttpStatusCode.InternalServerError, ErrorJson("API_ERROR", "INTERNAL_SERVER_ERROR"));
        await Should.ThrowAsync<ProviderUnavailableException>(() => _provider.SyncAsync(credential, null, Token));

        _http.On("/transactions/sync", HttpStatusCode.TooManyRequests, ErrorJson("RATE_LIMIT_EXCEEDED", "TRANSACTIONS_LIMIT"));
        var limited = await Should.ThrowAsync<ProviderUnavailableException>(() => _provider.SyncAsync(credential, null, Token));
        limited.Message.ShouldContain("busy");

        _http.Throw("/transactions/sync", new HttpRequestException("connection refused"));
        await Should.ThrowAsync<ProviderUnavailableException>(() => _provider.SyncAsync(credential, null, Token));

        _http.On("/transactions/sync", HttpStatusCode.BadGateway, "<html>bad gateway</html>");
        await Should.ThrowAsync<ProviderUnavailableException>(() => _provider.SyncAsync(credential, null, Token));
    }

    /// <summary>Revoking removes the item; revoking an already-removed item succeeds; other failures surface.</summary>
    /// <returns>A task.</returns>
    [Fact]
    public async Task RevokeIsIdempotent()
    {
        var credential = new ProviderCredential(AccessToken);
        _http.On("/item/remove", HttpStatusCode.OK, """{"request_id":"r"}""");
        await _provider.RevokeAsync(credential, Token);
        _http.BodyOf("/item/remove").GetProperty("access_token").GetString().ShouldBe(AccessToken);

        _http.On("/item/remove", HttpStatusCode.BadRequest, ErrorJson("ITEM_ERROR", "ITEM_NOT_FOUND"));
        await _provider.RevokeAsync(credential, Token);

        _http.On("/item/remove", HttpStatusCode.InternalServerError, ErrorJson("API_ERROR", "INTERNAL_SERVER_ERROR"));
        await Should.ThrowAsync<ProviderUnavailableException>(() => _provider.RevokeAsync(credential, Token));
    }

    /// <summary>Holdings are mapped with the security name.</summary>
    /// <returns>A task.</returns>
    [Fact]
    public async Task HoldingsAreMapped()
    {
        _http.On(
            "/investments/holdings/get",
            HttpStatusCode.OK,
            """
            {"accounts":[],"holdings":[{"account_id":"acc-ira","security_id":"sec-1","institution_price":10,"institution_value":1234.567,"quantity":123.4567}],
             "securities":[{"security_id":"sec-1","name":"Index Fund"}],"item":{"item_id":"item-1"},"request_id":"r"}
            """);

        var holding = (await _provider.GetHoldingsAsync(new ProviderCredential(AccessToken), Token)).ShouldHaveSingleItem();

        holding.ShouldBe(new HoldingSnapshot("acc-ira", "Index Fund", 123.4567m, 1234.57m));
    }

    /// <summary>The provider is for Plaid and reports it.</summary>
    [Fact]
    public void IsPlaid() => _provider.Code.ShouldBe(ProviderCode.Plaid);

    /// <summary>Across every success and failure path, no token reaches a log line or an exception message.</summary>
    /// <returns>A task.</returns>
    [Fact]
    public async Task TokensNeverReachLogsOrExceptionMessages()
    {
        var credential = new ProviderCredential(AccessToken);
        var messages = new List<string>();
        _http.On("/item/public_token/exchange", HttpStatusCode.OK, $$"""{"access_token":"{{AccessToken}}","item_id":"item-1","request_id":"r"}""");
        _http.On("/accounts/get", HttpStatusCode.InternalServerError, ErrorJson("API_ERROR", "INTERNAL_SERVER_ERROR"));
        _http.On("/item/remove", HttpStatusCode.InternalServerError, ErrorJson("API_ERROR", "INTERNAL_SERVER_ERROR"));
        _http.On("/transactions/sync", HttpStatusCode.BadRequest, ErrorJson("ITEM_ERROR", "ITEM_LOGIN_REQUIRED"));

        messages.Add((await Should.ThrowAsync<ProviderUnavailableException>(() => _provider.CompleteLinkAsync(new CompleteLinkRequest(PublicToken), Token))).ToString());
        messages.Add((await Should.ThrowAsync<ProviderReauthRequiredException>(() => _provider.SyncAsync(credential, null, Token))).ToString());
        _http.Throw("/transactions/sync", new HttpRequestException("boom"));
        messages.Add((await Should.ThrowAsync<ProviderUnavailableException>(() => _provider.SyncAsync(credential, null, Token))).Message);

        var everything = _logs.Text + string.Join('\n', messages);
        everything.ShouldNotBeEmpty();
        everything.ShouldNotContain(AccessToken);
        everything.ShouldNotContain(PublicToken);
        everything.ShouldContain("INTERNAL_SERVER_ERROR");
    }

    private static string ErrorJson(string type, string code) =>
        $$"""{"error_type":"{{type}}","error_code":"{{code}}","error_message":"provider text","display_message":null,"request_id":"req-error"}""";

    private static string SyncJson(string cursor, bool hasMore, bool empty = false)
    {
        const string added =
            """
            {"transaction_id":"t-debit","account_id":"acc-checking","amount":12.50,"date":"2026-12-01","pending":false,"name":"Coffee","merchant_name":"Blue Bottle","iso_currency_code":"USD"},
            {"transaction_id":"t-pay","account_id":"acc-checking","amount":-2000,"date":"2026-12-02","pending":false,"name":"Payroll","iso_currency_code":"USD"}
            """;
        const string modified = """{"transaction_id":"t-mod","account_id":"acc-checking","amount":-25,"date":"2026-12-03","pending":true,"name":"Refund"}""";
        const string removed = """{"transaction_id":"t-gone","account_id":"acc-checking"}""";
        const string accounts =
            """{"account_id":"acc-checking","name":"Plaid Checking","type":"depository","subtype":"checking","mask":"0000","balances":{"current":110,"available":100,"iso_currency_code":"USD"}}""";
        return "{\"accounts\":[" + accounts + "],"
            + "\"added\":[" + (empty ? string.Empty : added) + "],"
            + "\"modified\":[" + (empty ? string.Empty : modified) + "],"
            + "\"removed\":[" + (empty ? string.Empty : removed) + "],"
            + "\"next_cursor\":\"" + cursor + "\",\"has_more\":" + (hasMore ? "true" : "false")
            + ",\"transactions_update_status\":\"HISTORICAL_UPDATE_COMPLETE\",\"request_id\":\"r\"}";
    }

    private sealed class StubFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }

    // Answers by request path and records every request body, so tests can assert what was sent to Plaid.
    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly Dictionary<string, Func<HttpResponseMessage>> _routes = new(StringComparer.Ordinal);
        private readonly Dictionary<string, string> _bodies = new(StringComparer.Ordinal);

        public void On(string path, HttpStatusCode status, string json) =>
            _routes[path] = () => new HttpResponseMessage(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

        public void Throw(string path, Exception exception) => _routes[path] = () => throw exception;

        public JsonElement BodyOf(string path) => JsonDocument.Parse(_bodies[path]).RootElement.Clone();

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var path = request.RequestUri!.AbsolutePath;
            _bodies[path] = request.Content is null ? "{}" : await request.Content.ReadAsStringAsync(cancellationToken);
            return _routes.TryGetValue(path, out var respond)
                ? respond()
                : new HttpResponseMessage(HttpStatusCode.NotFound) { Content = new StringContent("{}") };
        }
    }
}
