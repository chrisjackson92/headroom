// SECURITY-CRITICAL: requires independent review
// /api/connections end to end over a real database and a scripted provider (SPR-003-BE T-038).
using System.Net;
using System.Text;
using System.Text.Json;
using Headroom.Api.Tests.TestSupport;
using Headroom.Application.Abstractions;
using Headroom.Domain.Common;
using Headroom.Infrastructure.Providers.Fake;
using Microsoft.EntityFrameworkCore;

namespace Headroom.Api.Tests.Connections;

/// <summary>Connections API.</summary>
public sealed class ConnectionsApiTests(ApiDatabase database) : IAsyncLifetime
{
    private readonly FakeAccountProvider _provider = new();
    private IdentityApp _app = null!;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    /// <inheritdoc />
    public ValueTask InitializeAsync()
    {
        _app = new IdentityApp(database, services => services.AddFakeAccountProvider(_provider));
        return ValueTask.CompletedTask;
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync() => _app.DisposeAsync();

    /// <summary>Every route needs a session.</summary>
    [Fact]
    public async Task RoutesRequireSignIn()
    {
        using var anonymous = _app.NewBrowser();
        var id = Guid.NewGuid();
        (await anonymous.GetAsync("/api/connections")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await anonymous.PostAsync("/api/connections/link-token", new { provider = "plaid", environment = "sandbox" })).StatusCode
            .ShouldBe(HttpStatusCode.Unauthorized);
        (await anonymous.PostAsync($"/api/connections/{id}/sync")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await anonymous.PostAsync($"/api/connections/{id}/reconnected")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await anonymous.DeleteAsync($"/api/connections/{id}")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    /// <summary>Link then list: the credential is encrypted at rest and never in a response.</summary>
    [Fact]
    public async Task ExchangeStoresEncryptedCredentialAndListsConnection()
    {
        var (browser, userId) = await NewUserAsync();
        var token = Script("pub-1", "item-1");

        using var response = await ExchangeAsync(browser, Guid.NewGuid(), token, "ins_1");

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var raw = await response.Content.ReadAsStringAsync(Token);
        raw.ShouldNotContain("access-fake");
        raw.ShouldNotContain("pub-1");
        using var json = JsonDocument.Parse(raw);
        json.RootElement.GetProperty("status").GetString().ShouldBe("active");
        json.RootElement.GetProperty("environment").GetString().ShouldBe("sandbox");
        json.RootElement.GetProperty("accounts").GetArrayLength().ShouldBe(2);

        await using var db = _app.Db(userId);
        var row = await db.Connections.AsNoTracking().SingleAsync(Token);
        row.EncryptedCredential.Length.ShouldBeGreaterThan(28);
        Encoding.UTF8.GetString(row.EncryptedCredential).ShouldNotContain("access-fake");
        row.KeyVersion.ShouldBe("local-v1");
        (await db.Accounts.AsNoTracking().CountAsync(Token)).ShouldBe(2);
        (await db.AuditEvents.AsNoTracking().AnyAsync(e => e.EventType == AuditEventType.ConnectionLinked, Token)).ShouldBeTrue();

        using var list = await browser.GetAsync("/api/connections");
        var listed = await Browser.JsonAsync(list);
        listed.GetArrayLength().ShouldBe(1);
        listed[0].GetProperty("institutionName").GetString().ShouldBe("Test Bank");
    }

    /// <summary>The same key with the same body replays the first answer without a second exchange.</summary>
    [Fact]
    public async Task ReplayWithSameKeyReturnsOriginalResponse()
    {
        var (browser, userId) = await NewUserAsync();
        var token = Script("pub-2", "item-2");
        var key = Guid.NewGuid();

        using var first = await ExchangeAsync(browser, key, token, "ins_2");
        using var second = await ExchangeAsync(browser, key, token, "ins_2");

        first.StatusCode.ShouldBe(HttpStatusCode.Created);
        second.StatusCode.ShouldBe(HttpStatusCode.Created);
        (await second.Content.ReadAsStringAsync(Token)).ShouldBe(await first.Content.ReadAsStringAsync(Token));
        _provider.ExchangeCalls.ShouldBe(1);
        await using var db = _app.Db(userId);
        (await db.Connections.AsNoTracking().CountAsync(Token)).ShouldBe(1);
    }

    /// <summary>The same key with a different body is a 422 on the key.</summary>
    [Fact]
    public async Task SameKeyWithDifferentBodyIsRejected()
    {
        var (browser, _) = await NewUserAsync();
        var token = Script("pub-3", "item-3");
        var key = Guid.NewGuid();
        (await ExchangeAsync(browser, key, token, "ins_3")).Dispose();

        using var other = await ExchangeAsync(browser, key, "another-public-token", "ins_3");

        other.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        var problem = await Problem.ReadAsync(other);
        problem.Json.GetProperty("errors").TryGetProperty("idempotencyKey", out _).ShouldBeTrue();
    }

    /// <summary>Parallel replays create exactly one connection; the others replay or wait with 409.</summary>
    [Fact]
    public async Task ConcurrentReplaysCreateOneConnection()
    {
        var (browser, userId) = await NewUserAsync();
        var token = Script("pub-4", "item-4");
        var key = Guid.NewGuid();

        var responses = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => ExchangeAsync(browser, key, token, "ins_4")));

        responses.Select(r => r.StatusCode).ShouldAllBe(s => s == HttpStatusCode.Created || s == HttpStatusCode.Conflict);
        responses.Count(r => r.StatusCode == HttpStatusCode.Created).ShouldBeGreaterThanOrEqualTo(1);
        _provider.ExchangeCalls.ShouldBe(1);
        await using var db = _app.Db(userId);
        (await db.Connections.AsNoTracking().CountAsync(Token)).ShouldBe(1);
        foreach (var response in responses)
        {
            response.Dispose();
        }
    }

    /// <summary>A failed attempt frees the key so the client can retry it.</summary>
    [Fact]
    public async Task FailedExchangeReleasesTheKey()
    {
        var (browser, _) = await NewUserAsync();
        var key = Guid.NewGuid();
        using var expired = await ExchangeAsync(browser, key, "pub-expired", "ins_5");
        expired.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);

        using var retry = await ExchangeAsync(browser, key, "pub-expired", "ins_5");

        retry.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await Problem.ReadAsync(retry)).Json.GetProperty("errors").TryGetProperty("publicToken", out _).ShouldBeTrue();
    }

    /// <summary>A second live connection to one institution is refused before anything is exchanged.</summary>
    [Fact]
    public async Task DuplicateInstitutionIsRefusedWithoutExchange()
    {
        var (browser, _) = await NewUserAsync();
        var first = Script("pub-6a", "item-6a");
        (await ExchangeAsync(browser, Guid.NewGuid(), first, "ins_6")).Dispose();
        var second = Script("pub-6b", "item-6b");

        using var duplicate = await ExchangeAsync(browser, Guid.NewGuid(), second, "ins_6");

        duplicate.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await Problem.ReadAsync(duplicate)).Code.ShouldBe("duplicate_connection");
        _provider.ExchangeCalls.ShouldBe(1);
    }

    /// <summary>Malformed bodies are 422 with field paths; a missing key is rejected.</summary>
    [Fact]
    public async Task InvalidBodiesAreRejected()
    {
        var (browser, _) = await NewUserAsync();
        using var invalid = await browser.PostAsync(
            "/api/connections/exchange",
            new { provider = "plaid", environment = "sandbox", publicToken = "", institutionId = "ins", institutionName = "Bank" },
            KeyHeader(Guid.NewGuid()));
        invalid.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await Problem.ReadAsync(invalid)).Json.GetProperty("errors").TryGetProperty("publicToken", out _).ShouldBeTrue();

        using var noKey = await browser.PostAsync(
            "/api/connections/exchange",
            new { provider = "plaid", environment = "sandbox", publicToken = "x", institutionId = "ins", institutionName = "Bank" });
        ((int)noKey.StatusCode).ShouldBeInRange(400, 422);
    }

    /// <summary>Unsafe requests need the antiforgery header.</summary>
    [Fact]
    public async Task UnsafeRequestsNeedAntiforgery()
    {
        var (browser, _) = await NewUserAsync();
        browser.SendAntiforgery = false;
        using var response = await browser.PostAsync("/api/connections/link-token", new { provider = "plaid", environment = "sandbox" });
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    /// <summary>Sandbox link tokens are open to every signed-in user.</summary>
    [Fact]
    public async Task SandboxLinkTokenIsAvailable()
    {
        var (browser, _) = await NewUserAsync();
        using var response = await browser.PostAsync("/api/connections/link-token", new { provider = "plaid", environment = "sandbox" });
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await Browser.JsonAsync(response);
        body.GetProperty("linkToken").GetString().ShouldStartWith("link-fake-");
        body.GetProperty("expiration").ValueKind.ShouldBe(JsonValueKind.String);
    }

    /// <summary>SECURITY-CRITICAL: production linking needs the allowlist flag first, then MFA.</summary>
    [Fact]
    public async Task ProductionNeedsRealLinkingAndMfa()
    {
        var (email, userId) = await _app.CreateUserAsync();
        using var browser = await _app.SignInAsync(email);
        var production = new { provider = "plaid", environment = "production" };
        var exchange = new
        {
            provider = "plaid",
            environment = "production",
            publicToken = "pub-prod",
            institutionId = "ins_p",
            institutionName = "Real Bank",
        };

        using var notAllowed = await browser.PostAsync("/api/connections/link-token", production);
        notAllowed.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await Problem.ReadAsync(notAllowed)).Code.ShouldBe("real_linking_disabled");
        using var notAllowedExchange = await browser.PostAsync("/api/connections/exchange", exchange, KeyHeader(Guid.NewGuid()));
        (await Problem.ReadAsync(notAllowedExchange)).Code.ShouldBe("real_linking_disabled");

        await using (var db = _app.Db())
        {
            await db.Users.Where(u => u.Id == userId).ExecuteUpdateAsync(s => s.SetProperty(u => u.RealLinkingEnabled, true), Token);
        }

        using var noMfa = await browser.PostAsync("/api/connections/link-token", production);
        noMfa.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await Problem.ReadAsync(noMfa)).Code.ShouldBe("mfa_required_for_action");
        _provider.ExchangeCalls.ShouldBe(0);

        using var setup = await browser.PostAsync("/api/me/mfa/setup");
        var key = (await Browser.JsonAsync(setup)).GetProperty("sharedKey").GetString()!;
        (await browser.PostAsync("/api/me/mfa/enable", new { code = Authenticator.Code(key) })).Dispose();

        using var allowed = await browser.PostAsync("/api/connections/link-token", production);
        allowed.StatusCode.ShouldBe(HttpStatusCode.OK);
        _provider.ResolvedEnvironments.ShouldContain(ProviderEnvironment.Production);
    }

    /// <summary>Another user's connection is a 404 on every route.</summary>
    [Fact]
    public async Task OtherUsersConnectionIsNotFound()
    {
        var (owner, _) = await NewUserAsync();
        var token = Script("pub-7", "item-7");
        using var created = await ExchangeAsync(owner, Guid.NewGuid(), token, "ins_7");
        var id = (await Browser.JsonAsync(created)).GetProperty("id").GetGuid();
        var (intruder, _) = await NewUserAsync();

        (await intruder.PostAsync($"/api/connections/{id}/sync")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await intruder.PostAsync($"/api/connections/{id}/reconnected")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await intruder.DeleteAsync($"/api/connections/{id}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        using var link = await intruder.PostAsync(
            "/api/connections/link-token", new { provider = "plaid", environment = "sandbox", connectionId = id });
        link.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await Browser.JsonAsync(await intruder.GetAsync("/api/connections"))).GetArrayLength().ShouldBe(0);
    }

    /// <summary>Sync is accepted for an active connection and refused when re-authentication is needed.</summary>
    [Fact]
    public async Task SyncAndReconnect()
    {
        var (browser, userId) = await NewUserAsync();
        var token = Script("pub-8", "item-8");
        using var created = await ExchangeAsync(browser, Guid.NewGuid(), token, "ins_8");
        var id = (await Browser.JsonAsync(created)).GetProperty("id").GetGuid();

        (await browser.PostAsync($"/api/connections/{id}/sync")).StatusCode.ShouldBe(HttpStatusCode.Accepted);

        await using (var db = _app.Db(userId))
        {
            await db.Connections.Where(c => c.Id == id).ExecuteUpdateAsync(
                s => s.SetProperty(c => c.Status, ConnectionStatus.ReauthRequired).SetProperty(c => c.StatusDetail, "ITEM_LOGIN_REQUIRED"),
                Token);
        }

        using var blocked = await browser.PostAsync($"/api/connections/{id}/sync");
        blocked.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await Problem.ReadAsync(blocked)).Code.ShouldBe("connection_reauth_required");

        using var update = await browser.PostAsync(
            "/api/connections/link-token", new { provider = "plaid", environment = "sandbox", connectionId = id });
        update.StatusCode.ShouldBe(HttpStatusCode.OK);
        _provider.LastSessionWasUpdateMode.ShouldBeTrue();

        (await browser.PostAsync($"/api/connections/{id}/reconnected")).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        await using var check = _app.Db(userId);
        var row = await check.Connections.AsNoTracking().SingleAsync(Token);
        row.Status.ShouldBe(ConnectionStatus.Active);
        row.StatusDetail.ShouldBeNull();
    }

    /// <summary>keepHistory revokes, wipes the credential and keeps the accounts; the institution can be linked again.</summary>
    [Fact]
    public async Task DisconnectKeepHistory()
    {
        var (browser, userId) = await NewUserAsync();
        var token = Script("pub-9", "item-9", out var item);
        using var created = await ExchangeAsync(browser, Guid.NewGuid(), token, "ins_9");
        var id = (await Browser.JsonAsync(created)).GetProperty("id").GetGuid();

        (await browser.DeleteAsync($"/api/connections/{id}")).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        item.Revoked.ShouldBeTrue();
        await using var db = _app.Db(userId);
        var row = await db.Connections.AsNoTracking().SingleAsync(Token);
        row.Status.ShouldBe(ConnectionStatus.Disconnected);
        row.EncryptedCredential.ShouldBeEmpty();
        (await db.Accounts.AsNoTracking().CountAsync(Token)).ShouldBe(2);
        (await db.AuditEvents.AsNoTracking().AnyAsync(e => e.EventType == AuditEventType.ConnectionRemoved, Token)).ShouldBeTrue();

        using var kept = await browser.GetAsync("/api/accounts");
        var keptAccount = (await Browser.JsonAsync(kept))[0];
        keptAccount.GetProperty("connectionId").ValueKind.ShouldBe(JsonValueKind.Null);
        keptAccount.GetProperty("institutionName").GetString().ShouldBe("Test Bank");

        var again = Script("pub-9b", "item-9b");
        using var relink = await ExchangeAsync(browser, Guid.NewGuid(), again, "ins_9");
        relink.StatusCode.ShouldBe(HttpStatusCode.Created);
        (await browser.PostAsync($"/api/connections/{id}/sync")).StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    /// <summary>deleteData removes the connection, its accounts and its transactions, even when the provider is down.</summary>
    [Fact]
    public async Task DisconnectDeleteDataSurvivesProviderOutage()
    {
        var (browser, userId) = await NewUserAsync();
        var token = Script("pub-10", "item-10", out var item);
        using var created = await ExchangeAsync(browser, Guid.NewGuid(), token, "ins_10");
        var id = (await Browser.JsonAsync(created)).GetProperty("id").GetGuid();
        item.RevokeFails = true;

        (await browser.DeleteAsync($"/api/connections/{id}?mode=deleteData")).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        await using var db = _app.Db(userId);
        (await db.Connections.AsNoTracking().CountAsync(Token)).ShouldBe(0);
        (await db.Accounts.AsNoTracking().CountAsync(Token)).ShouldBe(0);

        using var bad = await browser.DeleteAsync($"/api/connections/{Guid.NewGuid()}?mode=nonsense");
        bad.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
    }

    private async Task<(Browser Browser, Guid UserId)> NewUserAsync()
    {
        var (email, userId) = await _app.CreateUserAsync();
        return (await _app.SignInAsync(email), userId);
    }

    private string Script(string publicToken, string itemId) => Script(publicToken, itemId, out _);

    private string Script(string publicToken, string itemId, out FakeItem item)
    {
        item = _provider.Script(publicToken, new FakeItem { ItemId = itemId, Accounts = [Checking(itemId), Card(itemId)] });
        return publicToken;
    }

    private static Task<HttpResponseMessage> ExchangeAsync(Browser browser, Guid key, string publicToken, string institutionId)
    {
        return browser.PostAsync(
            "/api/connections/exchange",
            new { provider = "plaid", environment = "sandbox", publicToken, institutionId, institutionName = "Test Bank" },
            KeyHeader(key));
    }

    private static Dictionary<string, string> KeyHeader(Guid key) => new(StringComparer.Ordinal) { ["Idempotency-Key"] = key.ToString() };

    private static ProviderAccount Checking(string itemId) => new(
        $"{itemId}-chk", "Checking", "Total Checking", "0000", AccountType.Depository, "checking", AccountClassification.Asset, 1200.50m, 1100m, null, "USD");

    private static ProviderAccount Card(string itemId) => new(
        $"{itemId}-card", "Card", null, "1111", AccountType.Credit, "credit card", AccountClassification.Liability, 300m, null, 5000m, "USD");
}
