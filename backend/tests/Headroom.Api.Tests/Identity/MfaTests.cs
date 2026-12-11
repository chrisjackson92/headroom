// SECURITY-CRITICAL: requires independent review
// TOTP enrollment, second-factor sign-in, recovery codes and demo restrictions (SPR-002-BE T-024, CON-001 §2.3).
// The authenticator window is Identity's (±2 steps, EVO-006 item 3), so no test asserts a ±1 window; what bounds
// it is that failed codes count toward lockout, which these tests cover.
using System.Net;
using Headroom.Api.Tests.TestSupport;
using Headroom.Domain.Common;
using Headroom.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Headroom.Api.Tests.Identity;

/// <summary>Two-factor authentication.</summary>
public sealed class MfaTests(ApiDatabase database) : IAsyncLifetime
{
    private readonly IdentityApp _app = new(database);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    /// <inheritdoc />
    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    /// <inheritdoc />
    public ValueTask DisposeAsync() => _app.DisposeAsync();

    /// <summary>Enroll, then sign in with password and code; the same code cannot be replayed.</summary>
    [Fact]
    public async Task EnrollThenSignInWithCode()
    {
        var (email, userId) = await _app.CreateUserAsync();
        var (key, _) = await EnrollAsync(email);
        (await _app.UserRowAsync(userId)).TwoFactorEnabled.ShouldBeTrue();

        using var browser = _app.NewBrowser();
        using var password = await IdentityApp.LoginAsync(browser, email);
        password.StatusCode.ShouldBe(HttpStatusCode.OK);
        var step = await Browser.JsonAsync(password);
        step.GetProperty("status").GetString().ShouldBe("mfaRequired");
        step.GetProperty("user").ValueKind.ShouldBe(System.Text.Json.JsonValueKind.Null);
        browser.Cookies.ContainsKey("__Host-hr_session").ShouldBeFalse("no session before the second factor");
        browser.Cookies.ContainsKey("__Host-hr_2fa").ShouldBeTrue();
        using var early = await browser.GetAsync("/api/auth/me");
        early.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        var code = Authenticator.Code(key, 1);
        using var second = await browser.PostAsync("/api/auth/login/mfa", new { code });
        second.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await Browser.JsonAsync(second)).GetProperty("status").GetString().ShouldBe("signedIn");
        browser.Cookies.ContainsKey("__Host-hr_2fa").ShouldBeFalse();
        (await browser.GetAsync("/api/auth/me")).StatusCode.ShouldBe(HttpStatusCode.OK);

        using var replayBrowser = _app.NewBrowser();
        (await IdentityApp.LoginAsync(replayBrowser, email)).Dispose();
        using var replay = await replayBrowser.PostAsync("/api/auth/login/mfa", new { code });
        replay.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await Problem.ReadAsync(replay)).Code.ShouldBe("invalid_credentials");
    }

    /// <summary>The second-factor step is unavailable without the first, or after the 5-minute window.</summary>
    [Fact]
    public async Task SecondFactorNeedsAFreshPasswordStep()
    {
        var (email, _) = await _app.CreateUserAsync();
        var (key, _) = await EnrollAsync(email);

        using var cold = _app.NewBrowser();
        using var none = await cold.PostAsync("/api/auth/login/mfa", new { code = Authenticator.Code(key, 1) });
        none.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        using var browser = _app.NewBrowser();
        (await IdentityApp.LoginAsync(browser, email)).Dispose();
        _app.Clock.Advance(TimeSpan.FromMinutes(6));
        using var late = await browser.PostAsync("/api/auth/login/mfa", new { code = Authenticator.Code(key, -1) });
        late.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    /// <summary>Recovery codes are stored hashed, work once, and are audited.</summary>
    [Fact]
    public async Task RecoveryCodesAreHashedAndSingleUse()
    {
        var (email, userId) = await _app.CreateUserAsync();
        var (_, codes) = await EnrollAsync(email);
        codes.Count.ShouldBe(10);

        await using (var db = _app.Db())
        {
            var stored = await db.Set<IdentityUserToken<Guid>>().Where(t => t.UserId == userId && t.Name == "RecoveryCodes")
                .Select(t => t.Value).SingleAsync(Token);
            codes.ShouldAllBe(c => !stored!.Contains(c, StringComparison.OrdinalIgnoreCase));
        }

        using var first = _app.NewBrowser();
        (await IdentityApp.LoginAsync(first, email)).Dispose();
        using var ok = await first.PostAsync("/api/auth/login/mfa", new { recoveryCode = codes[0] });
        ok.StatusCode.ShouldBe(HttpStatusCode.OK);

        using var second = _app.NewBrowser();
        (await IdentityApp.LoginAsync(second, email)).Dispose();
        using var reuse = await second.PostAsync("/api/auth/login/mfa", new { recoveryCode = codes[0] });
        reuse.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        (await _app.AuditAsync(userId)).ShouldContain(e => e.EventType == AuditEventType.RecoveryCodeUsed);
        using var status = await first.GetAsync("/api/me/mfa");
        (await Browser.JsonAsync(status)).GetProperty("recoveryCodesRemaining").GetInt32().ShouldBe(9);
    }

    /// <summary>Wrong codes after a correct password count toward lockout like wrong passwords do.</summary>
    [Fact]
    public async Task FailedSecondFactorsCountTowardLockout()
    {
        var (email, userId) = await _app.CreateUserAsync();
        var (key, _) = await EnrollAsync(email);
        var wrong = Authenticator.WrongCode(key);

        using var browser = _app.NewBrowser();
        for (var i = 0; i < 5; i++)
        {
            (await IdentityApp.LoginAsync(browser, email)).Dispose();
            using var response = await browser.PostAsync("/api/auth/login/mfa", new { code = wrong });
            response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        }

        var row = await _app.UserRowAsync(userId);
        row.LockoutEnd.ShouldNotBeNull();
        row.LockoutCount.ShouldBe((short)1);

        // Locked: even the right password and a right code no longer sign in.
        using var locked = await IdentityApp.LoginAsync(browser, email);
        locked.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        var events = await _app.AuditAsync(userId);
        events.Count(e => e is { EventType: AuditEventType.MfaChallenge, FailureReason: AuditFailureReason.MfaFailed }).ShouldBe(5);
        events.ShouldContain(e => e.EventType == AuditEventType.LockoutStarted);
    }

    /// <summary>Setup is refused once enrolled; a wrong enable code is a 422 field error.</summary>
    [Fact]
    public async Task EnrollmentGuards()
    {
        var (email, _) = await _app.CreateUserAsync();
        using var browser = await _app.SignInAsync(email);
        using var setup = await browser.PostAsync("/api/me/mfa/setup");
        setup.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await Browser.JsonAsync(setup);
        var key = body.GetProperty("sharedKey").GetString()!;
        body.GetProperty("authenticatorUri").GetString()!.ShouldStartWith("otpauth://totp/Headroom:");

        using var wrong = await browser.PostAsync("/api/me/mfa/enable", new { code = Authenticator.WrongCode(key) });
        wrong.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await Problem.ReadAsync(wrong)).Json.GetProperty("errors").TryGetProperty("code", out _).ShouldBeTrue();

        (await browser.PostAsync("/api/me/mfa/enable", new { code = Authenticator.Code(key) })).Dispose();
        using var again = await browser.PostAsync("/api/me/mfa/setup");
        again.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        using var enableAgain = await browser.PostAsync("/api/me/mfa/enable", new { code = Authenticator.Code(key, 1) });
        enableAgain.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
    }

    /// <summary>Disabling needs password and code, and is refused while a production connection exists.</summary>
    [Fact]
    public async Task DisableNeedsCredentialsAndNoProductionConnections()
    {
        var (email, userId) = await _app.CreateUserAsync();
        var (key, _) = await EnrollAsync(email);
        using var browser = await SignInWithMfaAsync(email, key, 1);

        using var wrongPassword = await browser.PostAsync(
            "/api/me/mfa/disable", new { password = "not the password", code = Authenticator.Code(key, -1) });
        wrongPassword.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        await using (var db = _app.Db(userId))
        {
            db.Connections.Add(new Connection
            {
                UserId = userId,
                Provider = ProviderCode.Plaid,
                Environment = ProviderEnvironment.Production,
                InstitutionName = "Real Bank",
                EncryptedCredential = [1],
                WrappedDataKey = [2],
                KeyVersion = "test",
            });
            await db.SaveChangesAsync(Token);
        }

        using var blocked = await browser.PostAsync(
            "/api/me/mfa/disable", new { password = IdentityApp.Password, code = Authenticator.Code(key, -1) });
        blocked.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await Problem.ReadAsync(blocked)).Code.ShouldBe("conflict");
        (await _app.UserRowAsync(userId)).TwoFactorEnabled.ShouldBeTrue();

        await using (var db = _app.Db(userId))
        {
            await db.Connections.ExecuteDeleteAsync(Token);
        }

        using var disabled = await browser.PostAsync(
            "/api/me/mfa/disable", new { password = IdentityApp.Password, code = Authenticator.Code(key, 2) });
        disabled.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await _app.UserRowAsync(userId)).TwoFactorEnabled.ShouldBeFalse();
        (await _app.AuditAsync(userId)).ShouldContain(e => e.EventType == AuditEventType.MfaDisabled);

        using var notOn = await browser.PostAsync(
            "/api/me/mfa/disable", new { password = IdentityApp.Password, code = Authenticator.Code(key, 0) });
        notOn.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    /// <summary>Regenerating recovery codes needs a valid code and invalidates the old ones.</summary>
    [Fact]
    public async Task RecoveryCodesCanBeReplaced()
    {
        var (email, _) = await _app.CreateUserAsync();
        var (key, oldCodes) = await EnrollAsync(email);
        using var browser = await SignInWithMfaAsync(email, key, 1);

        using var wrong = await browser.PostAsync("/api/me/mfa/recovery-codes", new { code = Authenticator.WrongCode(key) });
        wrong.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);

        using var fresh = await browser.PostAsync("/api/me/mfa/recovery-codes", new { code = Authenticator.Code(key, -1) });
        fresh.StatusCode.ShouldBe(HttpStatusCode.OK);
        var newCodes = (await Browser.JsonAsync(fresh)).GetProperty("recoveryCodes").EnumerateArray().Select(c => c.GetString()!).ToList();
        newCodes.Count.ShouldBe(10);
        newCodes.Intersect(oldCodes).ShouldBeEmpty();

        using var other = _app.NewBrowser();
        (await IdentityApp.LoginAsync(other, email)).Dispose();
        using var old = await other.PostAsync("/api/auth/login/mfa", new { recoveryCode = oldCodes[0] });
        old.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    /// <summary>The demo user is refused on every notDemo route with demo_restricted.</summary>
    [Fact]
    public async Task DemoUserIsRestricted()
    {
        var (email, userId) = await _app.CreateUserAsync();
        using var browser = await _app.SignInAsync(email);
        await using (var db = _app.Db())
        {
            await db.Users.Where(u => u.Id == userId).ExecuteUpdateAsync(s => s.SetProperty(u => u.IsDemo, true), Token);
        }

        // Claims are rebuilt when the security stamp is next checked.
        _app.Clock.Advance(TimeSpan.FromMinutes(6));
        foreach (var path in new[]
        {
            "/api/me/change-password", "/api/me/mfa/setup", "/api/me/mfa/enable", "/api/me/mfa/disable", "/api/me/mfa/recovery-codes",
        })
        {
            using var response = await browser.PostAsync(path, new { currentPassword = "x", newPassword = "y", code = "1", password = "x" });
            response.StatusCode.ShouldBe(HttpStatusCode.Forbidden, path);
            (await Problem.ReadAsync(response)).Code.ShouldBe("demo_restricted", path);
        }

        (await browser.GetAsync("/api/me/mfa")).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    private async Task<(string Key, List<string> Codes)> EnrollAsync(string email)
    {
        using var browser = await _app.SignInAsync(email);
        using var setup = await browser.PostAsync("/api/me/mfa/setup");
        var key = (await Browser.JsonAsync(setup)).GetProperty("sharedKey").GetString()!;
        using var enable = await browser.PostAsync("/api/me/mfa/enable", new { code = Authenticator.Code(key) });
        enable.StatusCode.ShouldBe(HttpStatusCode.OK);
        var codes = (await Browser.JsonAsync(enable)).GetProperty("recoveryCodes").EnumerateArray().Select(c => c.GetString()!).ToList();
        return (key, codes);
    }

    private async Task<Browser> SignInWithMfaAsync(string email, string key, int stepOffset)
    {
        var browser = _app.NewBrowser();
        (await IdentityApp.LoginAsync(browser, email)).Dispose();
        using var second = await browser.PostAsync("/api/auth/login/mfa", new { code = Authenticator.Code(key, stepOffset) });
        second.StatusCode.ShouldBe(HttpStatusCode.OK);
        return browser;
    }
}
