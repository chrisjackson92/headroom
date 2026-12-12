// SECURITY-CRITICAL: requires independent review (background work runs as a user outside a request)
// The in-process worker end to end: exchange and the sync route queue work; the worker applies it as the right user.
using System.Net;
using Headroom.Api.Tests.TestSupport;
using Headroom.Application.Abstractions;
using Headroom.Domain.Common;
using Headroom.Infrastructure.Providers;
using Headroom.Infrastructure.Providers.Fake;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Headroom.Api.Tests.Connections;

/// <summary>The background sync worker.</summary>
public sealed class SyncWorkerTests(ApiDatabase database) : IAsyncLifetime
{
    private readonly FakeAccountProvider _provider = new();
    private IdentityApp _app = null!;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    /// <inheritdoc />
    public ValueTask InitializeAsync()
    {
        _app = new IdentityApp(database, services =>
        {
            services.AddFakeAccountProvider(_provider);
            services.AddHostedService<SyncWorker>();
        });
        return ValueTask.CompletedTask;
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync() => _app.DisposeAsync();

    /// <summary>Linking queues a first sync; the sync route queues the next; each runs for the owner only.</summary>
    [Fact]
    public async Task ExchangeAndSyncRouteRunTheWorkerAsTheOwner()
    {
        var (email, userId) = await _app.CreateUserAsync();
        using var browser = await _app.SignInAsync(email);
        var account = new ProviderAccount(
            "acc-w", "Checking", null, "0000", AccountType.Depository, "checking", AccountClassification.Asset, 10m, 10m, null, "USD");
        var item = _provider.Script("pub-w", new FakeItem { ItemId = "item-w", Accounts = [account] });
        item.AddPage(added: [Tx("w1", -3m)]);

        using var created = await browser.PostAsync(
            "/api/connections/exchange",
            new { provider = "plaid", environment = "sandbox", publicToken = "pub-w", institutionId = "ins_w", institutionName = "Bank" },
            new Dictionary<string, string> { ["Idempotency-Key"] = Guid.NewGuid().ToString() });
        created.StatusCode.ShouldBe(HttpStatusCode.Created);
        var id = (await Browser.JsonAsync(created)).GetProperty("id").GetGuid();

        (await WaitForTransactionCountAsync(userId, 1)).ShouldBe(1);

        item.AddPage(added: [Tx("w2", -4m)]);
        (await browser.PostAsync($"/api/connections/{id}/sync")).StatusCode.ShouldBe(HttpStatusCode.Accepted);
        (await WaitForTransactionCountAsync(userId, 2)).ShouldBe(2);

        await using var db = _app.Db(userId);
        (await db.Connections.AsNoTracking().SingleAsync(Token)).LastSyncedAt.ShouldNotBeNull();
    }

    /// <summary>The queue holds one entry per connection until the worker takes it.</summary>
    [Fact]
    public void DispatcherDeduplicatesWaitingConnections()
    {
        var dispatcher = new SyncDispatcher();
        var user = Guid.NewGuid();
        var connection = Guid.NewGuid();

        dispatcher.TryEnqueue(user, connection).ShouldBeTrue();
        dispatcher.TryEnqueue(user, connection).ShouldBeFalse();
        dispatcher.MarkStarted(connection);
        dispatcher.TryEnqueue(user, connection).ShouldBeTrue();
    }

    private async Task<int> WaitForTransactionCountAsync(Guid userId, int expected)
    {
        var deadline = TimeProvider.System.GetUtcNow().AddSeconds(20);
        var count = 0;
        while (TimeProvider.System.GetUtcNow() < deadline)
        {
            await using var db = _app.Db(userId);
            count = await db.Transactions.AsNoTracking().CountAsync(Token);
            if (count >= expected)
            {
                break;
            }

            await Task.Delay(100, Token);
        }

        return count;
    }

    private static ProviderTransaction Tx(string id, decimal amount) =>
        new(id, "acc-w", null, false, new DateOnly(2026, 12, 1), null, amount, "USD", "Coffee", null, null);
}
