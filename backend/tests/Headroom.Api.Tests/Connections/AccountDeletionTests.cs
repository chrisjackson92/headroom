// SECURITY-CRITICAL: requires independent review
// T-042 acceptance over HTTP: DELETE /api/me verifies password (and code), revokes providers, removes every row,
// ends the session, and keeps only a user-less audit trail.
using System.Net;
using System.Text.Json;
using Headroom.Api.Tests.TestSupport;
using Headroom.Application.Abstractions;
using Headroom.Domain.Common;
using Headroom.Domain.Entities;
using Headroom.Infrastructure.Providers.Fake;
using Microsoft.EntityFrameworkCore;

namespace Headroom.Api.Tests.Connections;

/// <summary>Account deletion.</summary>
public sealed class AccountDeletionTests(ApiDatabase database) : IAsyncLifetime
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

    /// <summary>A session is required.</summary>
    [Fact]
    public async Task RequiresSignIn()
    {
        using var anonymous = _app.NewBrowser();
        (await anonymous.DeleteAsync("/api/me", new { password = IdentityApp.Password })).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    /// <summary>The demo user cannot delete the shared account.</summary>
    [Fact]
    public async Task DemoUserIsRestricted()
    {
        var (email, userId) = await _app.CreateUserAsync();
        using var browser = await _app.SignInAsync(email);
        await using (var db = _app.Db())
        {
            await db.Users.Where(u => u.Id == userId).ExecuteUpdateAsync(s => s.SetProperty(u => u.IsDemo, true), Token);
        }

        _app.Clock.Advance(TimeSpan.FromMinutes(6)); // claims are rebuilt at the next security-stamp check
        using var response = await browser.DeleteAsync("/api/me", new { password = IdentityApp.Password });

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await Problem.ReadAsync(response)).Code.ShouldBe("demo_restricted");
        (await UserExistsAsync(userId)).ShouldBeTrue();
    }

    /// <summary>A wrong password deletes nothing, counts toward lockout, and a locked account cannot delete either.</summary>
    [Fact]
    public async Task WrongPasswordDeletesNothingAndCountsTowardLockout()
    {
        var (email, userId) = await _app.CreateUserAsync();
        using var browser = await _app.SignInAsync(email);

        for (var i = 0; i < 5; i++)
        {
            using var wrong = await browser.DeleteAsync("/api/me", new { password = "not the password" });
            wrong.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
            (await Problem.ReadAsync(wrong)).Code.ShouldBe("invalid_credentials");
        }

        using var locked = await browser.DeleteAsync("/api/me", new { password = IdentityApp.Password });

        locked.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await UserExistsAsync(userId)).ShouldBeTrue();
        (await _app.UserRowAsync(userId)).LockoutCount.ShouldBeGreaterThan((short)0);
        (await _app.AuditAsync(userId)).ShouldContain(e => e.EventType == AuditEventType.AccountDeleted && e.Outcome == AuditOutcome.Failure);
    }

    /// <summary>With MFA on, the code is required and checked.</summary>
    [Fact]
    public async Task MfaRequiresAValidCode()
    {
        var (email, userId) = await _app.CreateUserAsync();
        using var browser = await _app.SignInAsync(email);
        using var setup = await browser.PostAsync("/api/me/mfa/setup");
        var key = (await Browser.JsonAsync(setup)).GetProperty("sharedKey").GetString()!;
        (await browser.PostAsync("/api/me/mfa/enable", new { code = Authenticator.Code(key) })).Dispose();

        using var missing = await browser.DeleteAsync("/api/me", new { password = IdentityApp.Password });
        missing.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await Problem.ReadAsync(missing)).Json.GetProperty("errors").TryGetProperty("code", out _).ShouldBeTrue();

        using var wrong = await browser.DeleteAsync("/api/me", new { password = IdentityApp.Password, code = Authenticator.WrongCode(key) });
        wrong.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await UserExistsAsync(userId)).ShouldBeTrue();

        using var right = await browser.DeleteAsync("/api/me", new { password = IdentityApp.Password, code = Authenticator.Code(key, 1) });
        right.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await UserExistsAsync(userId)).ShouldBeFalse();
    }

    /// <summary>Everything the user owned is gone, providers were told, the session ended, and the audit trail is anonymous.</summary>
    [Fact]
    public async Task DeletionRemovesEverythingAndRevokesProviders()
    {
        var (email, userId) = await _app.CreateUserAsync();
        using var browser = await _app.SignInAsync(email);
        var first = await LinkAsync(browser, "one");
        var second = await LinkAsync(browser, "two");
        await SeedHistoryAsync(userId);
        var (_, bystanderId) = await _app.CreateUserAsync();
        await SeedHistoryAsync(bystanderId);

        using var response = await browser.DeleteAsync("/api/me", new { password = IdentityApp.Password });

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        first.Revoked.ShouldBeTrue();
        second.Revoked.ShouldBeTrue();
        (await UserExistsAsync(userId)).ShouldBeFalse();
        (await OwnedRowCountsAsync(userId)).ShouldAllBe(kv => kv.Value == 0, "every table with a user_id column is empty for the user");
        (await OwnedRowCountsAsync(bystanderId)).Values.Sum().ShouldBeGreaterThan(0, "other users keep their data");
        (await browser.GetAsync("/api/auth/me")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        await using var db = _app.Db();
        var emailRows = await db.Database
            .SqlQuery<int>($"SELECT count(*)::int AS \"Value\" FROM audit_events WHERE attempted_email = {email.ToLowerInvariant()}")
            .SingleAsync(Token);
        emailRows.ShouldBe(0, "the address is removed from retained audit rows");
        var deleted = await db.Database
            .SqlQuery<string>($"SELECT detail::text AS \"Value\" FROM audit_events WHERE event_type = 'account_deleted' AND user_id IS NULL AND outcome = 'success' ORDER BY created_at DESC LIMIT 1")
            .SingleAsync(Token);
        using var detail = JsonDocument.Parse(deleted);
        detail.RootElement.GetProperty("connections").GetInt32().ShouldBe(2);
        detail.RootElement.GetProperty("revoked_at_provider").GetInt32().ShouldBe(2);
        deleted.ShouldNotContain(email);

        using var again = _app.NewBrowser();
        using var login = await IdentityApp.LoginAsync(again, email);
        login.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    /// <summary>A provider outage is logged and does not stop the deletion.</summary>
    [Fact]
    public async Task ProviderFailureDoesNotBlockDeletion()
    {
        var (email, userId) = await _app.CreateUserAsync();
        using var browser = await _app.SignInAsync(email);
        var item = await LinkAsync(browser, "down");
        item.RevokeFails = true;

        using var response = await browser.DeleteAsync("/api/me", new { password = IdentityApp.Password });

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        item.Revoked.ShouldBeFalse();
        (await UserExistsAsync(userId)).ShouldBeFalse();
        (await OwnedRowCountsAsync(userId)).ShouldAllBe(kv => kv.Value == 0);
        _app.Logs.Events.ShouldContain(e => e.MessageTemplate.Text.Contains("Could not revoke connection", StringComparison.Ordinal));
    }

    private async Task<FakeItem> LinkAsync(Browser browser, string tag)
    {
        var publicToken = $"pub-{tag}-{Guid.NewGuid():N}";
        var item = _provider.Script(publicToken, new FakeItem { ItemId = "item-" + publicToken, Accounts = [Account(tag)] });
        using var created = await browser.PostAsync(
            "/api/connections/exchange",
            new { provider = "plaid", environment = "sandbox", publicToken, institutionId = "ins_" + publicToken, institutionName = "Bank " + tag },
            new Dictionary<string, string> { ["Idempotency-Key"] = Guid.NewGuid().ToString() });
        created.StatusCode.ShouldBe(HttpStatusCode.Created);
        return item;
    }

    private static ProviderAccount Account(string tag) => new(
        "acc-" + tag, "Checking", null, "0000", AccountType.Depository, "checking", AccountClassification.Asset, 10m, 10m, null, "USD");

    private async Task SeedHistoryAsync(Guid userId)
    {
        await using var db = _app.Db(userId);
        var account = new Account { UserId = userId, Name = "Manual", Type = AccountType.Other, Classification = AccountClassification.Asset, CurrentBalance = 1m };
        db.Accounts.Add(account);
        await db.SaveChangesAsync(Token);
        db.Transactions.Add(new Transaction
        {
            UserId = userId,
            AccountId = account.Id,
            Amount = -1m,
            Description = "Coffee",
            PostedDate = new DateOnly(2026, 12, 1),
        });
        db.AccountBalanceSnapshots.Add(new AccountBalanceSnapshot
        {
            UserId = userId,
            AccountId = account.Id,
            SnapshotDate = new DateOnly(2026, 12, 1),
            Balance = 1m,
        });
        await db.SaveChangesAsync(Token);
    }

    private async Task<bool> UserExistsAsync(Guid userId)
    {
        await using var db = _app.Db();
        return await db.Users.AsNoTracking().AnyAsync(u => u.Id == userId, Token);
    }

    private async Task<Dictionary<string, int>> OwnedRowCountsAsync(Guid userId)
    {
        // One static statement: PostgreSQL builds and runs a count per table that has a user_id column.
        await using var db = _app.Db();
        var rows = await db.Database
            .SqlQuery<OwnedRows>($"""
                SELECT c.table_name AS table_name,
                       (xpath('/row/n/text()', query_to_xml(
                           format('SELECT count(*) AS n FROM %I WHERE user_id = %L', c.table_name, {userId}), false, true, '')))[1]::text::int AS row_count
                FROM information_schema.columns c
                WHERE c.table_schema = 'public' AND c.column_name = 'user_id' AND c.table_name <> 'audit_events'
                """)
            .ToListAsync(Token);
        return rows.ToDictionary(r => r.TableName, r => r.RowCount, StringComparer.Ordinal);
    }

    private sealed record OwnedRows(string TableName, int RowCount);
}
