// SECURITY-CRITICAL: requires independent review
// Sign-in, sign-out and progressive lockout (SPR-002-BE T-022, CON-001 §2.4 and §6).
using System.Net;
using Headroom.Api.Tests.TestSupport;
using Headroom.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Headroom.Api.Tests.Identity;

/// <summary>Password sign-in.</summary>
public sealed class LoginAndLockoutTests(ApiDatabase database) : IAsyncLifetime
{
    private const string Wrong = "definitely not the password";
    private readonly IdentityApp _app = new(database);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    /// <inheritdoc />
    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    /// <inheritdoc />
    public ValueTask DisposeAsync() => _app.DisposeAsync();

    /// <summary>Unknown email, wrong password and locked account cannot be told apart.</summary>
    [Fact]
    public async Task FailuresAreIndistinguishable()
    {
        var (email, _) = await _app.CreateUserAsync();
        var (locked, _) = await _app.CreateUserAsync();
        using var browser = _app.NewBrowser();
        await FailAsync(browser, locked, 5);

        var shapes = new List<string>();
        foreach (var (address, password) in new[]
        {
            (IdentityApp.NewEmail(), Wrong),
            (email, Wrong),
            (locked, IdentityApp.Password),
        })
        {
            using var response = await IdentityApp.LoginAsync(browser, address, password);
            response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
            response.Headers.RetryAfter.ShouldBeNull();
            var problem = await Problem.ReadAsync(response);
            problem.Code.ShouldBe("invalid_credentials");
            shapes.Add(problem.Raw.Replace(problem.TraceId!, string.Empty, StringComparison.Ordinal));
        }

        shapes.Distinct().ShouldHaveSingleItem();
    }

    /// <summary>Lockouts escalate 15, 30, 60 minutes then 24 hours, and email the owner each time.</summary>
    [Fact]
    public async Task LockoutEscalates()
    {
        var (email, userId) = await _app.CreateUserAsync();
        using var browser = _app.NewBrowser();
        var mailBefore = _app.Mail.To(email).Count;
        var expected = new[] { 15, 30, 60, 1440, 1440 };

        for (var round = 0; round < expected.Length; round++)
        {
            await FailAsync(browser, email, 4);
            (await _app.UserRowAsync(userId)).LockoutEnd.ShouldSatisfyAllConditions(
                end => (end is null || end <= _app.Clock.GetUtcNow()).ShouldBeTrue("four failures do not lock"));
            await FailAsync(browser, email, 1);

            var row = await _app.UserRowAsync(userId);
            var duration = TimeSpan.FromMinutes(expected[round]);
            (row.LockoutEnd!.Value - _app.Clock.GetUtcNow()).ShouldBe(duration, TimeSpan.FromSeconds(1));
            row.AccessFailedCount.ShouldBe(0);
            _app.Mail.To(email).Count.ShouldBe(mailBefore + round + 1);

            _app.Clock.Advance(duration - TimeSpan.FromSeconds(5));
            using var stillLocked = await IdentityApp.LoginAsync(browser, email);
            stillLocked.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
            _app.Clock.Advance(TimeSpan.FromSeconds(10));

            // The 24-hour escalation window runs from the previous lockout, so a 24-hour lockout ends it.
            if (expected[round] == 1440)
            {
                break;
            }
        }

        var notice = _app.Mail.LastTo(email);
        notice.Subject.ShouldContain("locked");
        notice.TextBody.ShouldContain("IP address: 198.18.");
        notice.TextBody.ShouldContain("Chrome on Windows");
        notice.TextBody.ShouldContain("(Europe/Berlin)");

        using var after = await IdentityApp.LoginAsync(browser, email);
        after.StatusCode.ShouldBe(HttpStatusCode.OK);
        var cleared = await _app.UserRowAsync(userId);
        cleared.LockoutEnd.ShouldBeNull();
        cleared.LockoutCount.ShouldBe((short)0);
        (await _app.AuditAsync(userId)).ShouldContain(e => e.EventType == AuditEventType.LockoutCleared);
    }

    /// <summary>Parallel guesses cannot slip past the counter: the user row is locked while counting.</summary>
    [Fact]
    public async Task ConcurrentFailuresAllCount()
    {
        var (email, userId) = await _app.CreateUserAsync();
        var browsers = Enumerable.Range(0, 5).Select(_ => _app.NewBrowser()).ToList();
        foreach (var browser in browsers)
        {
            (await browser.GetAsync("/api/auth/csrf")).Dispose();
        }

        var responses = await Task.WhenAll(browsers.Select(b => IdentityApp.LoginAsync(b, email, Wrong)));

        responses.ShouldAllBe(r => r.StatusCode == HttpStatusCode.Unauthorized);
        (await _app.UserRowAsync(userId)).LockoutCount.ShouldBe((short)1);
        browsers.ForEach(b => b.Dispose());
    }

    /// <summary>Sign-out ends the session.</summary>
    [Fact]
    public async Task LogoutEndsTheSession()
    {
        var (email, userId) = await _app.CreateUserAsync();
        using var browser = await _app.SignInAsync(email);

        using var logout = await browser.PostAsync("/api/auth/logout");
        logout.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        using var me = await browser.GetAsync("/api/auth/me");
        me.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await _app.AuditAsync(userId)).ShouldContain(e => e.EventType == AuditEventType.Logout);
    }

    /// <summary>The 11th sign-in from one IP in a minute is 429, and is audited without the password.</summary>
    [Fact]
    public async Task RateLimitedSignInIsAudited()
    {
        var email = IdentityApp.NewEmail();
        using var browser = _app.NewBrowser();
        (await browser.GetAsync("/api/auth/csrf")).Dispose();
        browser.FixedIp = Browser.NextIp();

        for (var i = 0; i < 10; i++)
        {
            using var allowed = await IdentityApp.LoginAsync(browser, email, Wrong);
            allowed.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        }

        using var limited = await IdentityApp.LoginAsync(browser, email, Wrong);
        limited.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
        limited.Headers.RetryAfter.ShouldNotBeNull();

        await using var db = _app.Db();
        var row = await db.AuditEvents.IgnoreQueryFilters().AsNoTracking()
            .SingleAsync(e => e.AttemptedEmail == email && e.FailureReason == AuditFailureReason.RateLimited, Token);
        row.EventType.ShouldBe(AuditEventType.LoginAttempt);
        row.IpAddress!.ToString().ShouldBe(browser.FixedIp);
        _app.Logs.Events.Select(e => e.RenderMessage(null)).ShouldNotContain(m => m.Contains(Wrong, StringComparison.Ordinal));
    }

    /// <summary>The login body must carry both fields.</summary>
    [Fact]
    public async Task EmptyCredentialsAre422()
    {
        using var browser = _app.NewBrowser();
        using var response = await browser.PostAsync("/api/auth/login", new { email = " ", password = string.Empty });
        response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
    }

    private static async Task FailAsync(Browser browser, string email, int times)
    {
        for (var i = 0; i < times; i++)
        {
            using var response = await IdentityApp.LoginAsync(browser, email, Wrong);
            response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        }
    }
}
