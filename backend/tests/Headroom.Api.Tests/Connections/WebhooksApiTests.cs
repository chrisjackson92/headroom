// SECURITY-CRITICAL: requires independent review
// POST /api/webhooks/plaid end to end: real verifier with a fake signing key, real database, real worker.
using System.Net;
using System.Text;
using Headroom.Api.Tests.TestSupport;
using Headroom.Application.Abstractions;
using Headroom.Domain.Common;
using Headroom.Domain.Entities;
using Headroom.Infrastructure.Providers;
using Headroom.Infrastructure.Providers.Fake;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Headroom.Api.Tests.Connections;

/// <summary>Plaid webhooks.</summary>
public sealed class WebhooksApiTests(ApiDatabase database) : IAsyncLifetime
{
    private readonly FakeAccountProvider _provider = new();
    private readonly FakeWebhookSigner _signer = new();
    private IdentityApp _app = null!;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    /// <inheritdoc />
    public ValueTask InitializeAsync()
    {
        _app = new IdentityApp(database, services =>
        {
            services.AddFakeAccountProvider(_provider);
            services.AddFakeWebhookSigner(_signer);
            services.AddHostedService<SyncWorker>();
        });
        return ValueTask.CompletedTask;
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        await _app.DisposeAsync();
        _signer.Dispose();
    }

    /// <summary>No token, a forged token, a stale token and a token for another body are all 401, and nothing is stored.</summary>
    [Fact]
    public async Task InvalidSignaturesAreRejectedAndNothingIsStored()
    {
        var item = "item-" + Guid.NewGuid().ToString("N");
        var body = Body("TRANSACTIONS", "SYNC_UPDATES_AVAILABLE", item);
        var now = TimeProvider.System.GetUtcNow().ToUnixTimeSeconds();
        var before = await CountEventsAsync(item);

        (await PostAsync(body, null)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await PostAsync(body, "not.a.jwt")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await PostAsync(body, _signer.SignWithOtherKey(Raw(body), now))).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await PostAsync(body, _signer.Sign(Raw(body), now - 3600))).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await PostAsync(body, _signer.Sign(Raw("{}"), now))).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        using var none = await PostAsync(body, _signer.Sign(Raw(body), now, "none"));
        none.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await Problem.ReadAsync(none)).Code.ShouldBe("unauthenticated");

        (await CountEventsAsync(item)).ShouldBe(before);
    }

    /// <summary>A signed but malformed body is a 400.</summary>
    [Fact]
    public async Task SignedButMalformedBodyIsBadRequest()
    {
        foreach (var body in new[] { "not json", "[]", """{"webhook_type":"ITEM"}""", """{"webhook_type":1,"webhook_code":"X","item_id":"i"}""" })
        {
            using var response = await PostAsync(body, Sign(body));
            response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        }

        var huge = """{"webhook_type":"A","webhook_code":"B","item_id":"i","pad":"%s"}""".Replace("%s", new string('x', 70_000), StringComparison.Ordinal);
        using var tooBig = await PostAsync(huge, Sign(huge));
        tooBig.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    /// <summary>SYNC_UPDATES_AVAILABLE is verified, recorded, and syncs the owner's connection once, even when delivered twice.</summary>
    [Fact]
    public async Task SyncUpdatesAvailableSyncsOnceAndDedupes()
    {
        var (_, userId, itemId, item) = await LinkAsync();
        item.AddPage(added: [Tx(itemId, "hook-1")]);
        var body = Body("TRANSACTIONS", "SYNC_UPDATES_AVAILABLE", itemId);
        var token = Sign(body);

        using var first = await PostAsync(body, token);
        first.StatusCode.ShouldBe(HttpStatusCode.OK);
        await WaitForAsync(async () => (await ReadEventsAsync(itemId)).All(e => e.Status == WebhookEventStatus.Processed));
        using var second = await PostAsync(body, token);
        second.StatusCode.ShouldBe(HttpStatusCode.OK);
        await Task.Delay(500, Token);

        var events = await ReadEventsAsync(itemId);
        events.Count.ShouldBe(1);
        events[0].Status.ShouldBe(WebhookEventStatus.Processed);
        events[0].ProcessedAt.ShouldNotBeNull();
        item.SyncCalls.ShouldBe(2, "link queues one sync, the webhook one more; the duplicate adds none");
        await using var db = _app.Db(userId);
        (await db.Transactions.AsNoTracking().CountAsync(Token)).ShouldBe(1);
    }

    /// <summary>The stored payload is a small subset, not the raw body.</summary>
    [Fact]
    public async Task StoredPayloadIsASanitizedSubset()
    {
        var (_, _, itemId, _) = await LinkAsync();
        var body = $$"""{"webhook_type":"ITEM","webhook_code":"ERROR","item_id":"{{itemId}}","environment":"sandbox","error":{"error_type":"ITEM_ERROR","error_code":"ITEM_LOGIN_REQUIRED","error_message":"private words","display_message":"x"},"extra":"should not be kept"}""";

        using var posted = await PostAsync(body, Sign(body));
        posted.StatusCode.ShouldBe(HttpStatusCode.OK, string.Join("\n", _app.Logs.Events.Where(e => e.Exception is not null).Select(e => e.Exception!.ToString())));

        var payload = (await ReadEventsAsync(itemId)).Single().Payload;
        payload.ShouldContain("ITEM_LOGIN_REQUIRED");
        payload.ShouldNotContain("private words");
        payload.ShouldNotContain("should not be kept");
    }

    /// <summary>ITEM:ERROR with a login error, and USER_PERMISSION_REVOKED, require re-authentication; other errors set error.</summary>
    [Fact]
    public async Task ItemErrorsUpdateTheConnectionStatus()
    {
        var (connectionId, userId, itemId, _) = await LinkAsync();

        await PostSignedAsync(ItemError(itemId, "ITEM_LOGIN_REQUIRED"));
        await WaitForAsync(async () => (await StatusAsync(userId, connectionId)).Status == ConnectionStatus.ReauthRequired);
        (await StatusAsync(userId, connectionId)).StatusDetail.ShouldBe("ITEM_LOGIN_REQUIRED");

        await using (var db = _app.Db(userId))
        {
            await db.Connections.ExecuteUpdateAsync(s => s.SetProperty(c => c.Status, ConnectionStatus.Active), Token);
        }

        await PostSignedAsync(ItemError(itemId, "INSTITUTION_DOWN"));
        await WaitForAsync(async () => (await StatusAsync(userId, connectionId)).Status == ConnectionStatus.Error);
        (await StatusAsync(userId, connectionId)).StatusDetail.ShouldBe("INSTITUTION_DOWN");

        await PostSignedAsync(Body("ITEM", "USER_PERMISSION_REVOKED", itemId));
        await WaitForAsync(async () => (await StatusAsync(userId, connectionId)).Status == ConnectionStatus.ReauthRequired);
    }

    /// <summary>PENDING_EXPIRATION stores the consent expiry.</summary>
    [Fact]
    public async Task PendingExpirationStoresTheConsentDate()
    {
        var (connectionId, userId, itemId, _) = await LinkAsync();
        var body = $$"""{"webhook_type":"ITEM","webhook_code":"PENDING_EXPIRATION","item_id":"{{itemId}}","consent_expiration_time":"2027-01-15T10:00:00Z"}""";

        await PostSignedAsync(body);

        await WaitForAsync(async () => (await StatusAsync(userId, connectionId)).ConsentExpiresAt is not null);
        (await StatusAsync(userId, connectionId)).ConsentExpiresAt.ShouldBe(new DateTimeOffset(2027, 1, 15, 10, 0, 0, TimeSpan.Zero));
    }

    /// <summary>Unknown items, unhandled codes and holdings updates are acknowledged and recorded, nothing else.</summary>
    [Fact]
    public async Task UnknownItemsAndUnhandledCodesAreAcknowledged()
    {
        var (connectionId, userId, itemId, item) = await LinkAsync();
        await WaitForAsync(() => Task.FromResult(item.SyncCalls >= 1));
        var calls = item.SyncCalls;
        var stranger = "item-unknown-" + Guid.NewGuid().ToString("N");

        await PostSignedAsync(Body("TRANSACTIONS", "SYNC_UPDATES_AVAILABLE", stranger));
        await PostSignedAsync(Body("AUTH", "AUTOMATICALLY_VERIFIED", itemId));
        await PostSignedAsync(Body("HOLDINGS", "DEFAULT_UPDATE", itemId));

        await WaitForAsync(async () => (await ReadEventsAsync(itemId)).Count == 2 && (await ReadEventsAsync(itemId)).All(e => e.Status == WebhookEventStatus.Processed));
        (await ReadEventsAsync(stranger)).Single().Status.ShouldBe(WebhookEventStatus.Processed);
        item.SyncCalls.ShouldBe(calls);
        (await StatusAsync(userId, connectionId)).Status.ShouldBe(ConnectionStatus.Active);
    }

    private async Task<(Guid ConnectionId, Guid UserId, string ItemId, FakeItem Item)> LinkAsync()
    {
        var (email, userId) = await _app.CreateUserAsync();
        using var browser = await _app.SignInAsync(email);
        var itemId = "item-" + Guid.NewGuid().ToString("N");
        var publicToken = "pub-" + itemId;
        var account = new ProviderAccount(
            "acc-" + itemId, "Checking", null, "0000", AccountType.Depository, "checking", AccountClassification.Asset, 10m, 10m, null, "USD");
        var item = _provider.Script(publicToken, new FakeItem { ItemId = itemId, Accounts = [account] });
        using var created = await browser.PostAsync(
            "/api/connections/exchange",
            new { provider = "plaid", environment = "sandbox", publicToken, institutionId = "ins_" + itemId, institutionName = "Bank" },
            new Dictionary<string, string> { ["Idempotency-Key"] = Guid.NewGuid().ToString() });
        created.StatusCode.ShouldBe(HttpStatusCode.Created);
        var id = (await Browser.JsonAsync(created)).GetProperty("id").GetGuid();
        await WaitForAsync(async () => (await StatusAsync(userId, id)).LastSyncedAt is not null);
        return (id, userId, itemId, item);
    }

    private static ProviderTransaction Tx(string itemId, string id) =>
        new(id, "acc-" + itemId, null, false, new DateOnly(2026, 12, 1), null, -5m, "USD", "Coffee", null, null);

    private static string Body(string type, string code, string itemId) =>
        $$"""{"webhook_type":"{{type}}","webhook_code":"{{code}}","item_id":"{{itemId}}","environment":"sandbox"}""";

    private static string ItemError(string itemId, string errorCode) =>
        $$$"""{"webhook_type":"ITEM","webhook_code":"ERROR","item_id":"{{{itemId}}}","error":{"error_type":"ITEM_ERROR","error_code":"{{{errorCode}}}"}}""";

    private static byte[] Raw(string body) => Encoding.UTF8.GetBytes(body);

    private string Sign(string body) => _signer.Sign(Raw(body), TimeProvider.System.GetUtcNow().ToUnixTimeSeconds());

    private async Task PostSignedAsync(string body)
    {
        using var response = await PostAsync(body, Sign(body));
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    private async Task<HttpResponseMessage> PostAsync(string body, string? token)
    {
        // Straight to the host: a webhook has no session, no cookies and no antiforgery token.
        using var browser = _app.NewBrowser();
        browser.SendAntiforgery = false;
        return await browser.PostRawAsync("/api/webhooks/plaid", body, token is null ? null : new Dictionary<string, string> { ["Plaid-Verification"] = token });
    }

    private async Task<int> CountEventsAsync(string itemId) => (await ReadEventsAsync(itemId)).Count;

    private async Task<List<WebhookEvent>> ReadEventsAsync(string itemId)
    {
        await using var db = _app.Db();
        var all = await db.WebhookEvents.AsNoTracking().ToListAsync(Token);
        return all.Where(e => e.Payload.Contains(itemId, StringComparison.Ordinal)).ToList();
    }

    private async Task<Connection> StatusAsync(Guid userId, Guid connectionId)
    {
        await using var db = _app.Db(userId);
        return await db.Connections.AsNoTracking().SingleAsync(c => c.Id == connectionId, Token);
    }

    private static async Task WaitForAsync(Func<Task<bool>> condition)
    {
        var deadline = TimeProvider.System.GetUtcNow().AddSeconds(20);
        while (TimeProvider.System.GetUtcNow() < deadline)
        {
            if (await condition())
            {
                return;
            }

            await Task.Delay(100, Token);
        }

        (await condition()).ShouldBeTrue("the condition was not met in time");
    }
}
