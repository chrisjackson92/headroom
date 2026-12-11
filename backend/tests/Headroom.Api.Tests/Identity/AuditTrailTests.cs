// SECURITY-CRITICAL: requires independent review
// The audit trail and the user's view of it (SPR-002-BE T-025, CON-001 §2.6, CON-002 §2).
using System.Net;
using System.Text.Json;
using Headroom.Api.Tests.TestSupport;
using Headroom.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Headroom.Api.Tests.Identity;

/// <summary>Audit rows and <c>GET /api/me/security-events</c>.</summary>
public sealed class AuditTrailTests(ApiDatabase database) : IAsyncLifetime
{
    private readonly IdentityApp _app = new(database);

    /// <inheritdoc />
    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    /// <inheritdoc />
    public ValueTask DisposeAsync() => _app.DisposeAsync();

    /// <summary>A failed then a successful sign-in write exactly these rows, with IP, agent and no secrets.</summary>
    [Fact]
    public async Task SignInsAreRecordedExactly()
    {
        var (email, userId) = await _app.CreateUserAsync();
        using var browser = _app.NewBrowser();
        browser.FixedIp = "203.0.113.9";
        browser.UserAgent = "TestAgent/1.0";

        (await IdentityApp.LoginAsync(browser, email.ToUpperInvariant(), "wrong password here")).Dispose();
        (await IdentityApp.LoginAsync(browser, email)).Dispose();
        (await browser.PostAsync("/api/auth/logout")).Dispose();

        var rows = await _app.AuditAsync(userId);
        rows.Select(r => (r.EventType, r.Outcome, r.FailureReason)).ToList().ShouldBe(
        [
            (AuditEventType.LoginAttempt, AuditOutcome.Failure, AuditFailureReason.BadPassword),
            (AuditEventType.LoginAttempt, AuditOutcome.Success, null),
            (AuditEventType.Logout, AuditOutcome.Success, null),
        ]);
        rows.ShouldAllBe(r => r.IpAddress!.ToString() == "203.0.113.9" && r.UserAgent == "TestAgent/1.0");
        rows[0].AttemptedEmail.ShouldBe(email, "stored lowercase");
        rows.ShouldAllBe(r => (r.CreatedAt - _app.Clock.GetUtcNow()).Duration() < TimeSpan.FromMilliseconds(1));
        rows.Select(r => r.Detail ?? string.Empty).ShouldAllBe(d => !d.Contains("password", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Unknown emails are audited with no user; locked attempts are a distinct internal reason.</summary>
    [Fact]
    public async Task UnknownAndLockedAttemptsAreRecorded()
    {
        var unknown = IdentityApp.NewEmail();
        var (email, userId) = await _app.CreateUserAsync();
        using var browser = _app.NewBrowser();

        (await IdentityApp.LoginAsync(browser, unknown, "whatever password")).Dispose();
        for (var i = 0; i < 6; i++)
        {
            (await IdentityApp.LoginAsync(browser, email, "wrong password here")).Dispose();
        }

        await using var db = _app.Db();
        var row = await db.AuditEvents.IgnoreQueryFilters().AsNoTracking()
            .SingleAsync(e => e.AttemptedEmail == unknown, TestContext.Current.CancellationToken);
        row.UserId.ShouldBeNull();
        row.FailureReason.ShouldBe(AuditFailureReason.UnknownUser);

        var rows = await _app.AuditAsync(userId);
        rows.Count(r => r.FailureReason == AuditFailureReason.BadPassword).ShouldBe(5);
        rows.Count(r => r.FailureReason == AuditFailureReason.LockedOut).ShouldBe(1);
        var started = rows.Single(r => r.EventType == AuditEventType.LockoutStarted);
        started.Outcome.ShouldBeNull();
        JsonDocument.Parse(started.Detail!).RootElement.GetProperty("lockout_minutes").GetInt32().ShouldBe(15);
    }

    /// <summary>A hostile user agent is bounded to the column size before it is stored.</summary>
    [Fact]
    public async Task StoredTextIsBounded()
    {
        var (email, userId) = await _app.CreateUserAsync();
        using var browser = _app.NewBrowser();
        browser.UserAgent = new string('A', 2000);

        (await IdentityApp.LoginAsync(browser, email, "wrong password here")).Dispose();

        var row = (await _app.AuditAsync(userId))[^1];
        row.UserAgent!.Length.ShouldBe(256);
    }

    /// <summary>A user sees only their own history, newest first, with camelCase types and no failure reasons.</summary>
    [Fact]
    public async Task SecurityEventsAreIsolatedAndShaped()
    {
        var (a, _) = await _app.CreateUserAsync();
        var (b, _) = await _app.CreateUserAsync();
        using var other = _app.NewBrowser();
        (await IdentityApp.LoginAsync(other, b, "wrong password here")).Dispose();

        using var browser = await _app.SignInAsync(a);
        (await IdentityApp.LoginAsync(_app.NewBrowser(), a, "wrong password here")).Dispose();
        _app.Clock.Advance(TimeSpan.FromSeconds(1));

        using var response = await browser.GetAsync("/api/me/security-events");
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var page = await Browser.JsonAsync(response);
        var items = page.GetProperty("items").EnumerateArray().ToList();
        items.Count.ShouldBe(2);
        items.Select(i => i.GetProperty("eventType").GetString()).ShouldAllBe(t => t == "loginAttempt");
        items.Select(i => i.GetProperty("outcome").GetString()).ShouldBe(["failure", "success"], ignoreOrder: true);
        items[0].GetProperty("occurredAt").GetString()!.ShouldEndWith("Z");
        items.Select(i => i.EnumerateObject().Select(p => p.Name).ToList()).ShouldAllBe(names => !names.Contains("failureReason") && !names.Contains("attemptedEmail"));
        page.GetProperty("nextCursor").ValueKind.ShouldBe(JsonValueKind.Null);
        items.Select(i => i.GetProperty("userAgent").GetString()).ShouldAllBe(u => u!.Contains("Chrome", StringComparison.Ordinal));
    }

    /// <summary>Pages are stable: no gaps or repeats, even when every row has the same timestamp.</summary>
    [Fact]
    public async Task PagingWalksEveryEventOnce()
    {
        var (email, userId) = await _app.CreateUserAsync();
        using var browser = _app.NewBrowser();
        for (var i = 0; i < 4; i++)
        {
            (await IdentityApp.LoginAsync(browser, email, "wrong password here")).Dispose();
        }

        using var signed = await _app.SignInAsync(email);
        var seen = new List<string>();
        string? cursor = null;
        var pages = 0;
        do
        {
            var query = $"/api/me/security-events?limit=3{(cursor is null ? string.Empty : "&cursor=" + Uri.EscapeDataString(cursor))}";
            using var response = await signed.GetAsync(query);
            response.StatusCode.ShouldBe(HttpStatusCode.OK, await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
            var page = await Browser.JsonAsync(response);
            seen.AddRange(page.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("id").GetString()!));
            cursor = page.GetProperty("nextCursor").GetString();
            pages++;
        }
        while (cursor is not null && pages < 20);

        var expected = (await _app.AuditAsync(userId)).Select(r => r.Id.ToString()).ToList();
        seen.Count.ShouldBe(expected.Count);
        seen.Distinct().Count().ShouldBe(seen.Count);
        seen.OrderBy(x => x, StringComparer.Ordinal).ShouldBe(expected.OrderBy(x => x, StringComparer.Ordinal));
        pages.ShouldBeGreaterThan(1);
    }

    /// <summary>Out-of-range limits and unreadable cursors are 422; anonymous callers are 401.</summary>
    [Fact]
    public async Task QueryValidation()
    {
        var (email, _) = await _app.CreateUserAsync();
        using var browser = await _app.SignInAsync(email);
        foreach (var query in new[] { "limit=0", "limit=201", "cursor=not-a-cursor", "cursor=" + new string('A', 500) })
        {
            using var response = await browser.GetAsync("/api/me/security-events?" + query);
            response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity, query);
        }

        using var anonymous = _app.NewBrowser();
        (await anonymous.GetAsync("/api/me/security-events")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }
}
