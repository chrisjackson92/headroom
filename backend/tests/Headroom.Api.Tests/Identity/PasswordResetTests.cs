// SECURITY-CRITICAL: requires independent review
// Forgot and reset password (SPR-002-BE T-023, CON-001 §2.4-§2.5).
using System.Net;
using Headroom.Api.Tests.TestSupport;
using Headroom.Domain.Common;
using Headroom.Infrastructure.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace Headroom.Api.Tests.Identity;

/// <summary>Password recovery.</summary>
public sealed class PasswordResetTests(ApiDatabase database) : IAsyncLifetime
{
    private const string NewPassword = "a brand new long passphrase";
    private readonly IdentityApp _app = new(database);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    /// <inheritdoc />
    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    /// <inheritdoc />
    public ValueTask DisposeAsync() => _app.DisposeAsync();

    /// <summary>Known and unknown addresses get the same answer; only the known one gets mail.</summary>
    [Fact]
    public async Task ForgotIsSilentAboutAccounts()
    {
        var (email, _) = await _app.CreateUserAsync();
        var unknown = IdentityApp.NewEmail();
        using var browser = _app.NewBrowser();
        var before = _app.Mail.To(email).Count;

        using var known = await browser.PostAsync("/api/auth/forgot-password", new { email });
        using var stranger = await browser.PostAsync("/api/auth/forgot-password", new { email = unknown });

        known.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        stranger.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        (await known.Content.ReadAsStringAsync(Token)).ShouldBe(await stranger.Content.ReadAsStringAsync(Token));
        _app.Mail.To(email).Count.ShouldBe(before + 1);
        _app.Mail.To(unknown).ShouldBeEmpty();
    }

    /// <summary>The link resets once, clears a lockout, ends other sessions and is audited.</summary>
    [Fact]
    public async Task ResetWorksOnceClearsLockoutAndEndsSessions()
    {
        var (email, userId) = await _app.CreateUserAsync();
        using var session = await _app.SignInAsync(email);
        using var browser = _app.NewBrowser();
        for (var i = 0; i < 5; i++)
        {
            (await IdentityApp.LoginAsync(browser, email, "wrong password here")).Dispose();
        }

        (await browser.PostAsync("/api/auth/forgot-password", new { email })).Dispose();
        var query = IdentityApp.LinkQuery(_app.Mail.LastTo(email));
        query["email"].ShouldBe(email);
        var body = new { email, token = query["token"], newPassword = NewPassword };

        using var reset = await browser.PostAsync("/api/auth/reset-password", body);
        reset.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        using var replay = await browser.PostAsync("/api/auth/reset-password", body);
        replay.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await Problem.ReadAsync(replay)).Code.ShouldBe("invalid_token");

        var row = await _app.UserRowAsync(userId);
        row.LockoutEnd.ShouldBeNull();
        row.LockoutCount.ShouldBe((short)0);

        // Other sessions end once the security stamp is next checked (every 5 minutes).
        _app.Clock.Advance(TimeSpan.FromMinutes(6));
        using var old = await session.GetAsync("/api/auth/me");
        old.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        using var oldPassword = await IdentityApp.LoginAsync(browser, email);
        oldPassword.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        using var newLogin = await IdentityApp.LoginAsync(browser, email, NewPassword);
        newLogin.StatusCode.ShouldBe(HttpStatusCode.OK);

        var types = (await _app.AuditAsync(userId)).Select(e => e.EventType).ToList();
        types.ShouldContain(AuditEventType.PasswordResetRequested);
        types.ShouldContain(AuditEventType.PasswordChanged);
        types.ShouldContain(AuditEventType.LockoutCleared);
    }

    /// <summary>An expired token is the same 400 as a wrong one.</summary>
    [Fact]
    public async Task ExpiredTokenIsRejected()
    {
        var (email, _) = await _app.CreateUserAsync();
        await using var shortLived = new IdentityApp(database, services =>
            services.Configure<PasswordResetTokenOptions>(o => o.TokenLifespan = TimeSpan.Zero));
        using var browser = shortLived.NewBrowser();

        (await browser.PostAsync("/api/auth/forgot-password", new { email })).Dispose();
        var token = IdentityApp.LinkQuery(shortLived.Mail.LastTo(email))["token"];
        await Task.Delay(50, Token);

        using var response = await browser.PostAsync(
            "/api/auth/reset-password", new { email, token, newPassword = NewPassword });
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await Problem.ReadAsync(response)).Code.ShouldBe("invalid_token");
    }

    /// <summary>Tokens for another account, unknown accounts and junk all look the same.</summary>
    [Fact]
    public async Task WrongTokensAreIndistinguishable()
    {
        var (first, _) = await _app.CreateUserAsync();
        var (second, _) = await _app.CreateUserAsync();
        using var browser = _app.NewBrowser();
        (await browser.PostAsync("/api/auth/forgot-password", new { email = first })).Dispose();
        var firstToken = IdentityApp.LinkQuery(_app.Mail.LastTo(first))["token"];

        var raws = new List<string>();
        foreach (var (email, token) in new[] { (second, firstToken), (IdentityApp.NewEmail(), firstToken), (first, "AAAA"), (first, "%%%") })
        {
            using var response = await browser.PostAsync(
                "/api/auth/reset-password", new { email, token, newPassword = NewPassword });
            response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
            var problem = await Problem.ReadAsync(response);
            raws.Add(problem.Raw.Replace(problem.TraceId!, string.Empty, StringComparison.Ordinal));
        }

        raws.Distinct().ShouldHaveSingleItem();
    }

    /// <summary>The new password is held to the same rules as registration.</summary>
    [Fact]
    public async Task WeakAndBreachedPasswordsAre422()
    {
        var (email, _) = await _app.CreateUserAsync();
        using var browser = _app.NewBrowser();
        (await browser.PostAsync("/api/auth/forgot-password", new { email })).Dispose();
        var token = IdentityApp.LinkQuery(_app.Mail.LastTo(email))["token"];

        foreach (var password in new[] { "short", FakeBreachList.Breached })
        {
            using var response = await browser.PostAsync(
                "/api/auth/reset-password", new { email, token, newPassword = password });
            response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
            (await Problem.ReadAsync(response)).Json.GetProperty("errors").TryGetProperty("newPassword", out _).ShouldBeTrue();
        }
    }
}
