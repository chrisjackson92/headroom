// SECURITY-CRITICAL: requires independent review (the sync decrypts provider credentials)
// T-039 acceptance: cursor loop, idempotent pages, removals, pending to posted, user data is never overwritten.
using Headroom.Application.Abstractions;
using Headroom.Application.Exceptions;
using Headroom.Application.Features.Connections;
using Headroom.Application.Jobs;
using Headroom.Application.Tests.TestSupport;
using Headroom.Domain.Common;
using Headroom.Domain.Entities;
using Headroom.Infrastructure.Configuration;
using Headroom.Infrastructure.Persistence;
using Headroom.Infrastructure.Providers.Fake;
using Headroom.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace Headroom.Application.Tests.Connections;

/// <summary>Tests of <see cref="ConnectionSyncService"/> against PostgreSQL and a scripted provider.</summary>
public sealed class ConnectionSyncServiceTests(PostgresFixture fixture)
{
    private static readonly DateOnly Day = new(2026, 12, 1);
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 12, 11, 12, 0, 0, TimeSpan.Zero));

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    /// <summary>Pages are applied in order, the cursor follows them, and the connection is marked synced.</summary>
    /// <returns>A task.</returns>
    [Fact]
    public async Task InitialSyncAppliesAllPagesAndAdvancesTheCursor()
    {
        var h = await Harness.CreateAsync(fixture, _clock);
        h.Item.AddPage(added: [Tx("t1", -10m), Tx("t2", 20m)]).AddPage(added: [Tx("t3", -5m)], removed: ["unknown"]);

        var summary = await h.SyncAsync();

        summary.Outcome.ShouldBe(SyncOutcome.Completed);
        (summary.Added, summary.Modified, summary.Removed).ShouldBe((3, 0, 0));
        h.Item.CursorsSeen.ShouldBe([null, "c1"]);
        var connection = await h.ConnectionAsync();
        connection.SyncCursor.ShouldBe("c2");
        connection.LastSyncedAt.ShouldBe(_clock.GetUtcNow());
        connection.Status.ShouldBe(ConnectionStatus.Active);
        (await h.TransactionsAsync()).Select(t => t.ExternalTransactionId).ShouldBe(["t1", "t2", "t3"], ignoreOrder: true);
        h.Hook.Calls.ShouldBe(1);
    }

    /// <summary>A page that is delivered again (cursor lost before it was saved) changes nothing.</summary>
    /// <returns>A task.</returns>
    [Fact]
    public async Task ReplayingAPageCreatesNoDuplicates()
    {
        var h = await Harness.CreateAsync(fixture, _clock);
        h.Item.AddPage(added: [Tx("t1", -10m), Tx("t2", 20m)]);
        await h.SyncAsync();
        await h.ResetCursorAsync();

        var again = await h.SyncAsync();

        again.Added.ShouldBe(0);
        again.Modified.ShouldBe(2);
        (await h.TransactionsAsync()).Count.ShouldBe(2);
    }

    /// <summary>Removed transactions are deleted; zero amounts and unknown accounts are ignored.</summary>
    /// <returns>A task.</returns>
    [Fact]
    public async Task RemovedAreDeletedAndInvalidRowsSkipped()
    {
        var h = await Harness.CreateAsync(fixture, _clock);
        h.Item.AddPage(added: [Tx("t1", -10m), Tx("t2", -20m)])
            .AddPage(
                added: [Tx("zero", 0m), Tx("orphan", -1m, account: "missing-account")],
                removed: ["t1"]);

        var summary = await h.SyncAsync();

        summary.Removed.ShouldBe(1);
        (await h.TransactionsAsync()).Select(t => t.ExternalTransactionId).ShouldBe(["t2"]);
    }

    /// <summary>A posted transaction takes over its pending row: one row, same ID, the user's edits intact.</summary>
    /// <returns>A task.</returns>
    [Fact]
    public async Task PendingBecomesPostedWithoutDoubleCountingOrLosingUserData()
    {
        var h = await Harness.CreateAsync(fixture, _clock);
        h.Item.AddPage(added: [Tx("pending-1", -42m, pending: true)]);
        await h.SyncAsync();
        var pendingRow = (await h.TransactionsAsync()).Single();
        var categoryId = await h.EditAsync(pendingRow.Id);
        h.Item.AddPage(added: [Tx("posted-1", -42.5m, pendingId: "pending-1")], removed: ["pending-1"]);

        var summary = await h.SyncAsync();

        var rows = await h.TransactionsAsync();
        var row = rows.ShouldHaveSingleItem();
        row.Id.ShouldBe(pendingRow.Id);
        row.ExternalTransactionId.ShouldBe("posted-1");
        row.PendingExternalId.ShouldBe("pending-1");
        row.IsPending.ShouldBeFalse();
        row.Amount.ShouldBe(-42.5m);
        row.CategoryId.ShouldBe(categoryId);
        row.CategorySource.ShouldBe(CategorySource.User);
        row.Notes.ShouldBe("my note");
        row.IsExcluded.ShouldBeTrue();
        summary.Removed.ShouldBe(0);
    }

    /// <summary>A modification updates the provider's fields and never the user's category, notes or exclusion.</summary>
    /// <returns>A task.</returns>
    [Fact]
    public async Task ModifiedNeverOverwritesUserFields()
    {
        var h = await Harness.CreateAsync(fixture, _clock);
        h.Item.AddPage(added: [Tx("t1", -10m)]);
        await h.SyncAsync();
        var id = (await h.TransactionsAsync()).Single().Id;
        var categoryId = await h.EditAsync(id);
        h.Item.AddPage(modified: [Tx("t1", -12m, description: "Renamed by bank")]);

        await h.SyncAsync();

        var row = (await h.TransactionsAsync()).Single();
        row.Amount.ShouldBe(-12m);
        row.Description.ShouldBe("Renamed by bank");
        row.CategoryId.ShouldBe(categoryId);
        row.Notes.ShouldBe("my note");
        row.IsExcluded.ShouldBeTrue();
    }

    /// <summary>Balances follow the provider; the user's account name and flags are kept.</summary>
    /// <returns>A task.</returns>
    [Fact]
    public async Task AccountBalancesUpdateButUserEditsStay()
    {
        var h = await Harness.CreateAsync(fixture, _clock);
        h.Item.AddPage();
        await h.SyncAsync();
        await using (var db = fixture.CreateContext(h.UserId))
        {
            await db.Accounts.ExecuteUpdateAsync(
                s => s.SetProperty(a => a.Name, "My renamed account").SetProperty(a => a.IncludeInNetWorth, false), Token);
        }

        h.Item.AddPage(accounts: [Harness.Account() with { CurrentBalance = 999.99m }]);
        await h.SyncAsync();

        await using var check = fixture.CreateContext(h.UserId);
        var account = await check.Accounts.AsNoTracking().SingleAsync(Token);
        account.Name.ShouldBe("My renamed account");
        account.IncludeInNetWorth.ShouldBeFalse();
        account.CurrentBalance.ShouldBe(999.99m);
        account.BalanceAsOf.ShouldBe(_clock.GetUtcNow());
    }

    /// <summary>Re-authentication is recorded and stops further syncs until the user reconnects.</summary>
    /// <returns>A task.</returns>
    [Fact]
    public async Task ReauthRequiredIsRecordedAndBlocksFurtherSyncs()
    {
        var h = await Harness.CreateAsync(fixture, _clock);
        h.Item.NextSyncError = new ProviderReauthRequiredException("login required");

        var first = await h.SyncAsync();
        var second = await h.SyncAsync();

        first.Outcome.ShouldBe(SyncOutcome.ReauthRequired);
        second.Outcome.ShouldBe(SyncOutcome.Skipped);
        var connection = await h.ConnectionAsync();
        connection.Status.ShouldBe(ConnectionStatus.ReauthRequired);
        connection.StatusDetail.ShouldBe("ITEM_LOGIN_REQUIRED");
        h.Item.SyncCalls.ShouldBe(0);
        h.Hook.Calls.ShouldBe(0);
    }

    /// <summary>A provider outage keeps the cursor, marks the connection, and the next good sync clears it.</summary>
    /// <returns>A task.</returns>
    [Fact]
    public async Task ProviderOutageKeepsTheCursorAndRecovers()
    {
        var h = await Harness.CreateAsync(fixture, _clock);
        h.Item.AddPage(added: [Tx("t1", -1m)]);
        await h.SyncAsync();
        h.Item.NextSyncError = new ProviderUnavailableException("down");

        var failed = await h.SyncAsync();

        failed.Outcome.ShouldBe(SyncOutcome.Failed);
        var connection = await h.ConnectionAsync();
        connection.Status.ShouldBe(ConnectionStatus.Error);
        connection.SyncCursor.ShouldBe("c1");

        var recovered = await h.SyncAsync();
        recovered.Outcome.ShouldBe(SyncOutcome.Completed);
        (await h.ConnectionAsync()).Status.ShouldBe(ConnectionStatus.Active);
    }

    /// <summary>A second sync of the same connection while one runs does nothing.</summary>
    /// <returns>A task.</returns>
    [Fact]
    public async Task ConcurrentSyncIsSkipped()
    {
        var h = await Harness.CreateAsync(fixture, _clock);
        h.Locks.Held = true;

        var summary = await h.SyncAsync();

        summary.Outcome.ShouldBe(SyncOutcome.Skipped);
        h.Item.SyncCalls.ShouldBe(0);
        h.Locks.Names.ShouldHaveSingleItem().ShouldBe($"sync:{h.ConnectionId:N}");
    }

    /// <summary>Another user's connection cannot be synced: the query filter hides it.</summary>
    /// <returns>A task.</returns>
    [Fact]
    public async Task OtherUsersConnectionIsInvisible()
    {
        var h = await Harness.CreateAsync(fixture, _clock);
        var intruder = await UserGraph.SeedBareUserAsync(fixture, fixture.ConnectionString);
        await using var db = fixture.CreateContext(intruder);
        var service = h.NewService(db);

        var summary = await service.SyncAsync(h.ConnectionId, Token);

        summary.Outcome.ShouldBe(SyncOutcome.Skipped);
        h.Item.SyncCalls.ShouldBe(0);
    }

    private static ProviderTransaction Tx(
        string id, decimal amount, string account = Harness.AccountId, bool pending = false, string? pendingId = null, string description = "Coffee") =>
        new(id, account, pendingId, pending, Day, Day, amount, "USD", description, "Merchant", "FOOD_AND_DRINK_COFFEE");

    private sealed class CountingHook : IPostSyncHook
    {
        public int Calls { get; private set; }

        public Task OnSyncedAsync(SyncSummary summary, CancellationToken cancellationToken)
        {
            Calls++;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeLocks : IJobLockProvider
    {
        public bool Held { get; set; }

        public List<string> Names { get; } = [];

        public Task<IAsyncDisposable?> TryAcquireAsync(string jobName, CancellationToken cancellationToken)
        {
            Names.Add(jobName);
            return Task.FromResult<IAsyncDisposable?>(Held ? null : new Releaser());
        }

        private sealed class Releaser : IAsyncDisposable
        {
            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        }
    }

    private sealed class Harness
    {
        public const string AccountId = "acc-1";

        private readonly PostgresFixture _fixture;
        private readonly FakeTimeProvider _clock;
        private readonly FakeAccountProvider _provider;
        private readonly EnvelopeEncryptor _encryption;

        private Harness(PostgresFixture fixture, FakeTimeProvider clock, FakeAccountProvider provider, EnvelopeEncryptor encryption, FakeItem item)
        {
            _fixture = fixture;
            _clock = clock;
            _provider = provider;
            _encryption = encryption;
            Item = item;
        }

        public Guid UserId { get; private init; }

        public Guid ConnectionId { get; private init; }

        public FakeItem Item { get; }

        public CountingHook Hook { get; } = new();

        public FakeLocks Locks { get; } = new();

        public static ProviderAccount Account() => new(
            AccountId, "Checking", "Total Checking", "0000", AccountType.Depository, "checking", AccountClassification.Asset, 100m, 90m, null, "USD");

        public static async Task<Harness> CreateAsync(PostgresFixture fixture, FakeTimeProvider clock)
        {
            var userId = await UserGraph.SeedBareUserAsync(fixture, fixture.ConnectionString);
            var provider = new FakeAccountProvider(clock);
            var encryption = new EnvelopeEncryptor(
                new LocalDevKeyWrapper(Options.Create(new CryptoOptions { LocalDevKek = Convert.ToBase64String(new byte[32]) })),
                NullLogger<EnvelopeEncryptor>.Instance);
            var publicToken = "pub-" + Guid.NewGuid().ToString("N");
            var item = provider.Script(publicToken, new FakeItem { ItemId = "item-" + Guid.NewGuid().ToString("N"), Accounts = [Account()] });
            var link = await provider.CompleteLinkAsync(new CompleteLinkRequest(publicToken), Token);

            var connectionId = Guid.CreateVersion7();
            var secret = await encryption.EncryptAsync(link.Credential.Secret, ConnectionService.CredentialContext(connectionId), Token);
            await using var db = fixture.CreateContext(userId);
            db.Connections.Add(new Connection
            {
                Id = connectionId,
                UserId = userId,
                Provider = ProviderCode.Plaid,
                Environment = ProviderEnvironment.Sandbox,
                ExternalItemId = link.ExternalItemId,
                InstitutionId = "ins_" + connectionId.ToString("N"),
                InstitutionName = "Test Bank",
                EncryptedCredential = secret.Ciphertext,
                WrappedDataKey = secret.WrappedDataKey,
                KeyVersion = secret.KeyVersion,
            });
            await db.SaveChangesAsync(Token);
            return new Harness(fixture, clock, provider, encryption, item) { UserId = userId, ConnectionId = connectionId };
        }

        public ConnectionSyncService NewService(AppDbContext db) =>
            new(db, _provider, _encryption, Locks, Hook, _clock, NullLogger<ConnectionSyncService>.Instance);

        public async Task<SyncSummary> SyncAsync()
        {
            await using var db = _fixture.CreateContext(UserId);
            return await NewService(db).SyncAsync(ConnectionId, Token);
        }

        public async Task<Connection> ConnectionAsync()
        {
            await using var db = _fixture.CreateContext(UserId);
            return await db.Connections.AsNoTracking().SingleAsync(c => c.Id == ConnectionId, Token);
        }

        public async Task<List<Transaction>> TransactionsAsync()
        {
            await using var db = _fixture.CreateContext(UserId);
            return await db.Transactions.AsNoTracking().ToListAsync(Token);
        }

        public async Task ResetCursorAsync()
        {
            await using var db = _fixture.CreateContext(UserId);
            await db.Connections.ExecuteUpdateAsync(s => s.SetProperty(c => c.SyncCursor, (string?)null), Token);
        }

        /// <summary>Plays the user: category, note and exclusion on one transaction.</summary>
        /// <param name="transactionId">Transaction.</param>
        /// <returns>The category used.</returns>
        public async Task<Guid> EditAsync(Guid transactionId)
        {
            await using var db = _fixture.CreateContext(UserId);
            var category = new Category { UserId = UserId, Name = "Mine" };
            db.Categories.Add(category);
            await db.SaveChangesAsync(Token);
            await db.Transactions.Where(t => t.Id == transactionId).ExecuteUpdateAsync(
                s => s.SetProperty(t => t.CategoryId, category.Id)
                    .SetProperty(t => t.CategorySource, CategorySource.User)
                    .SetProperty(t => t.Notes, "my note")
                    .SetProperty(t => t.IsExcluded, true),
                Token);
            return category.Id;
        }
    }
}
