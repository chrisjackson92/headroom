// T-041 acceptance: snapshot-balances and sync-connections are idempotent (run twice, same state).
using Headroom.Application.Abstractions;
using Headroom.Application.Features.Connections;
using Headroom.Application.Jobs;
using Headroom.Application.Tests.TestSupport;
using Headroom.Domain.Common;
using Headroom.Domain.Entities;
using Headroom.Infrastructure.Providers.Fake;
using Headroom.Infrastructure.Security;
using Headroom.Jobs;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace Headroom.Application.Tests.Jobs;

/// <summary>The two connection jobs through the jobs CLI against PostgreSQL.</summary>
public sealed class ConnectionJobsTests(PostgresFixture fixture)
{
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 12, 10, 23, 30, 0, TimeSpan.Zero));
    private readonly FakeAccountProvider _provider = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    /// <summary>One row per account and user-local date; a second run changes nothing but fresh balances.</summary>
    /// <returns>A task.</returns>
    [Fact]
    public async Task SnapshotBalancesWritesOneRowPerAccountAndLocalDate()
    {
        var cs = await fixture.CreateDatabaseAsync("jobs_snapshots", migrate: true);
        var tokyo = await SeedUserAsync(cs, "Asia/Tokyo");
        var losAngeles = await SeedUserAsync(cs, "America/Los_Angeles");
        var tokyoAccounts = await SeedAccountsAsync(cs, tokyo);
        await SeedAccountsAsync(cs, losAngeles);

        (await RunAsync(SnapshotBalancesJob.Name, cs)).ShouldBe(JobsEntryPoint.ExitSuccess);
        var first = await SnapshotsAsync(cs);
        (await RunAsync(SnapshotBalancesJob.Name, cs)).ShouldBe(JobsEntryPoint.ExitSuccess);
        var second = await SnapshotsAsync(cs);

        first.Count.ShouldBe(4, "two accounts with a balance per user; the closed and balance-less ones are skipped");
        second.Select(s => (s.AccountId, s.SnapshotDate, s.Balance)).ShouldBe(first.Select(s => (s.AccountId, s.SnapshotDate, s.Balance)), ignoreOrder: true);
        first.Where(s => s.UserId == tokyo).ShouldAllBe(s => s.SnapshotDate == new DateOnly(2026, 12, 11));
        first.Where(s => s.UserId == losAngeles).ShouldAllBe(s => s.SnapshotDate == new DateOnly(2026, 12, 10));

        await using (var db = fixture.CreateContext(tokyo, cs))
        {
            await db.Accounts.Where(a => a.Id == tokyoAccounts[0]).ExecuteUpdateAsync(s => s.SetProperty(a => a.CurrentBalance, 777.77m), Token);
        }

        (await RunAsync(SnapshotBalancesJob.Name, cs)).ShouldBe(JobsEntryPoint.ExitSuccess);
        var third = await SnapshotsAsync(cs);
        third.Count.ShouldBe(4);
        third.Single(s => s.AccountId == tokyoAccounts[0]).Balance.ShouldBe(777.77m);
    }

    /// <summary>Only active or errored connections that are stale or never synced are synced, and a second run does nothing.</summary>
    /// <returns>A task.</returns>
    [Fact]
    public async Task SyncConnectionsSyncsOnlyStaleHealthyConnectionsAndIsIdempotent()
    {
        var cs = await fixture.CreateDatabaseAsync("jobs_sync", migrate: true);
        var user = await SeedUserAsync(cs, "Europe/Berlin");
        var now = _clock.GetUtcNow();
        var stale = await AddConnectionAsync(cs, user, ConnectionStatus.Active, now.AddHours(-7));
        var never = await AddConnectionAsync(cs, user, ConnectionStatus.Active, null);
        var errored = await AddConnectionAsync(cs, user, ConnectionStatus.Error, now.AddHours(-8));
        var fresh = await AddConnectionAsync(cs, user, ConnectionStatus.Active, now.AddHours(-1));
        var reauth = await AddConnectionAsync(cs, user, ConnectionStatus.ReauthRequired, now.AddHours(-9));
        var removed = await AddConnectionAsync(cs, user, ConnectionStatus.Disconnected, now.AddHours(-9));

        (await RunAsync(SyncConnectionsJob.Name, cs)).ShouldBe(JobsEntryPoint.ExitSuccess);

        new[] { stale, never, errored }.ShouldAllBe(c => c.Item.SyncCalls == 1);
        new[] { fresh, reauth, removed }.ShouldAllBe(c => c.Item.SyncCalls == 0);
        await using (var db = fixture.CreateContext(user, cs))
        {
            var rows = await db.Connections.AsNoTracking().ToDictionaryAsync(c => c.Id, Token);
            new[] { stale, never, errored }.ShouldAllBe(c => rows[c.Id].LastSyncedAt == now && rows[c.Id].Status == ConnectionStatus.Active);
            rows[reauth.Id].Status.ShouldBe(ConnectionStatus.ReauthRequired);
        }

        (await RunAsync(SyncConnectionsJob.Name, cs)).ShouldBe(JobsEntryPoint.ExitSuccess);

        new[] { stale, never, errored }.ShouldAllBe(c => c.Item.SyncCalls == 1, "a second run finds nothing stale");
    }

    private async Task<int> RunAsync(string job, string connectionString)
    {
        using var usage = new StringWriter();
        return await JobsEntryPoint.RunAsync(
            [job],
            usage,
            builder =>
            {
                builder.Configuration.Sources.Clear();
                builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:Headroom"] = connectionString,
                    ["Crypto:LocalDevKek"] = Convert.ToBase64String(new byte[32]),
                });
                builder.Environment.EnvironmentName = Microsoft.Extensions.Hosting.Environments.Development; // local key wrapper
                builder.Services.AddSingleton<TimeProvider>(_clock);
                builder.Services.AddFakeAccountProvider(_provider);
            },
            Token);
    }

    private async Task<Guid> SeedUserAsync(string cs, string timeZone)
    {
        var userId = await UserGraph.SeedBareUserAsync(fixture, cs);
        await using var db = fixture.CreateContext(userId, cs);
        await db.Users.Where(u => u.Id == userId).ExecuteUpdateAsync(s => s.SetProperty(u => u.TimeZone, timeZone), Token);
        return userId;
    }

    private async Task<List<Guid>> SeedAccountsAsync(string cs, Guid userId)
    {
        await using var db = fixture.CreateContext(userId, cs);
        var accounts = new List<Account>
        {
            new() { UserId = userId, Name = "Checking", Type = AccountType.Depository, Classification = AccountClassification.Asset, CurrentBalance = 100m },
            new() { UserId = userId, Name = "Card", Type = AccountType.Credit, Classification = AccountClassification.Liability, CurrentBalance = 50m },
            new() { UserId = userId, Name = "No balance", Type = AccountType.Other, Classification = AccountClassification.Asset },
            new()
            {
                UserId = userId, Name = "Closed", Type = AccountType.Depository, Classification = AccountClassification.Asset,
                CurrentBalance = 5m, ClosedAt = _clock.GetUtcNow(),
            },
        };
        db.Accounts.AddRange(accounts);
        await db.SaveChangesAsync(Token);
        return accounts.Select(a => a.Id).ToList();
    }

    private async Task<(Guid Id, FakeItem Item)> AddConnectionAsync(string cs, Guid userId, ConnectionStatus status, DateTimeOffset? lastSyncedAt)
    {
        var publicToken = "pub-" + Guid.NewGuid().ToString("N");
        var item = _provider.Script(publicToken, new FakeItem { ItemId = "item-" + publicToken, Accounts = [] });
        var link = await _provider.CompleteLinkAsync(new CompleteLinkRequest(publicToken), Token);
        var encryption = new EnvelopeEncryptor(
            new LocalDevKeyWrapper(Microsoft.Extensions.Options.Options.Create(new Headroom.Infrastructure.Configuration.CryptoOptions { LocalDevKek = Convert.ToBase64String(new byte[32]) })),
            Microsoft.Extensions.Logging.Abstractions.NullLogger<EnvelopeEncryptor>.Instance);
        var id = Guid.CreateVersion7();
        var secret = await encryption.EncryptAsync(link.Credential.Secret, ConnectionService.CredentialContext(id), Token);
        await using var db = fixture.CreateContext(userId, cs);
        db.Connections.Add(new Connection
        {
            Id = id,
            UserId = userId,
            Provider = ProviderCode.Plaid,
            Environment = ProviderEnvironment.Sandbox,
            ExternalItemId = link.ExternalItemId,
            InstitutionId = "ins_" + id.ToString("N"),
            InstitutionName = "Bank",
            EncryptedCredential = secret.Ciphertext,
            WrappedDataKey = secret.WrappedDataKey,
            KeyVersion = secret.KeyVersion,
            Status = status,
            LastSyncedAt = lastSyncedAt,
        });
        await db.SaveChangesAsync(Token);
        return (id, item);
    }

    private async Task<List<AccountBalanceSnapshot>> SnapshotsAsync(string cs)
    {
        // Snapshots are user-owned; read them per user so the query filter is satisfied.
        var rows = new List<AccountBalanceSnapshot>();
        await using var db = fixture.CreateContext(null, cs);
        var userIds = await db.Users.AsNoTracking().Select(u => u.Id).ToListAsync(Token);
        foreach (var userId in userIds)
        {
            await using var scoped = fixture.CreateContext(userId, cs);
            rows.AddRange(await scoped.AccountBalanceSnapshots.AsNoTracking().ToListAsync(Token));
        }

        return rows;
    }
}
