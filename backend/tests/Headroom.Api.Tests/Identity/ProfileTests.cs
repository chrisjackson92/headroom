// SECURITY-CRITICAL: requires independent review
// Profile, password change and session revocation (SPR-002-BE T-026, CON-002 §2).
using System.Net;
using Headroom.Api.Tests.TestSupport;
using Headroom.Domain.Common;

namespace Headroom.Api.Tests.Identity;

/// <summary>The signed-in user's own account.</summary>
public sealed class ProfileTests(ApiDatabase database) : IAsyncLifetime
{
    private const string NewPassword = "a brand new long passphrase";
    private readonly IdentityApp _app = new(database);

    /// <inheritdoc />
    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    /// <inheritdoc />
    public ValueTask DisposeAsync() => _app.DisposeAsync();

    /// <summary>Only supplied fields change; whitespace is trimmed.</summary>
    [Fact]
    public async Task PatchChangesOnlySuppliedFields()
    {
        var (email, userId) = await _app.CreateUserAsync();
        using var browser = await _app.SignInAsync(email);

        using var name = await browser.PatchAsync("/api/me", new { displayName = "  New Name " });
        name.StatusCode.ShouldBe(HttpStatusCode.OK);
        var me = await Browser.JsonAsync(name);
        me.GetProperty("displayName").GetString().ShouldBe("New Name");
        me.GetProperty("timeZone").GetString().ShouldBe("Europe/Berlin");

        using var zone = await browser.PatchAsync("/api/me", new { timeZone = "America/New_York" });
        (await Browser.JsonAsync(zone)).GetProperty("displayName").GetString().ShouldBe("New Name");
        (await _app.UserRowAsync(userId)).TimeZone.ShouldBe("America/New_York");

        using var empty = await browser.PatchAsync("/api/me", new { });
        empty.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    /// <summary>Bad values are 422 with a field error and change nothing.</summary>
    [Theory]
    [InlineData("timeZone", "Mars/Olympus")]
    [InlineData("timeZone", "")]
    [InlineData("displayName", " ")]
    [InlineData("displayName", "line\nbreak")]
    public async Task InvalidPatchIs422(string field, string value)
    {
        var (email, userId) = await _app.CreateUserAsync();
        using var browser = await _app.SignInAsync(email);

        using var response = await browser.PatchAsync("/api/me", new Dictionary<string, string> { [field] = value });

        response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await Problem.ReadAsync(response)).Json.GetProperty("errors").TryGetProperty(field, out _).ShouldBeTrue();
        var row = await _app.UserRowAsync(userId);
        row.TimeZone.ShouldBe("Europe/Berlin");
        row.DisplayName.ShouldBe("Test User");
    }

    /// <summary>Changing the password ends other sessions after the next stamp check but keeps this one.</summary>
    [Fact]
    public async Task ChangePasswordRevokesOtherSessions()
    {
        var (email, userId) = await _app.CreateUserAsync();
        using var current = await _app.SignInAsync(email);
        using var other = await _app.SignInAsync(email);

        using var wrong = await current.PostAsync(
            "/api/me/change-password", new { currentPassword = "not my password", newPassword = NewPassword });
        wrong.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await Problem.ReadAsync(wrong)).Code.ShouldBe("invalid_credentials");

        using var weak = await current.PostAsync(
            "/api/me/change-password", new { currentPassword = IdentityApp.Password, newPassword = "short" });
        weak.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);

        using var changed = await current.PostAsync(
            "/api/me/change-password", new { currentPassword = IdentityApp.Password, newPassword = NewPassword });
        changed.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await current.GetAsync("/api/auth/me")).StatusCode.ShouldBe(HttpStatusCode.OK);
        _app.Clock.Advance(TimeSpan.FromMinutes(6));
        (await current.GetAsync("/api/auth/me")).StatusCode.ShouldBe(HttpStatusCode.OK, "this session was re-issued");
        (await other.GetAsync("/api/auth/me")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized, "a second session is revoked");

        using var fresh = _app.NewBrowser();
        (await IdentityApp.LoginAsync(fresh, email)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await IdentityApp.LoginAsync(fresh, email, NewPassword)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await _app.AuditAsync(userId)).ShouldContain(e => e.EventType == AuditEventType.PasswordChanged && e.Outcome == AuditOutcome.Success);
    }

    /// <summary>Wrong current passwords count toward lockout.</summary>
    [Fact]
    public async Task WrongCurrentPasswordsCountTowardLockout()
    {
        var (email, userId) = await _app.CreateUserAsync();
        using var browser = await _app.SignInAsync(email);

        for (var i = 0; i < 5; i++)
        {
            using var response = await browser.PostAsync(
                "/api/me/change-password", new { currentPassword = "not my password", newPassword = NewPassword });
            response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        }

        (await _app.UserRowAsync(userId)).LockoutCount.ShouldBe((short)1);
        using var locked = await browser.PostAsync(
            "/api/me/change-password", new { currentPassword = IdentityApp.Password, newPassword = NewPassword });
        locked.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    /// <summary>Revoke-all ends every session, including the caller's, immediately for the caller.</summary>
    [Fact]
    public async Task RevokeAllEndsEverySession()
    {
        var (email, userId) = await _app.CreateUserAsync();
        using var first = await _app.SignInAsync(email);
        using var second = await _app.SignInAsync(email);

        using var revoke = await first.PostAsync("/api/me/sessions/revoke-all");
        revoke.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await first.GetAsync("/api/auth/me")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        _app.Clock.Advance(TimeSpan.FromMinutes(6));
        (await second.GetAsync("/api/auth/me")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await _app.AuditAsync(userId)).ShouldContain(e => e.EventType == AuditEventType.Logout && e.Detail!.Contains("all_sessions", StringComparison.Ordinal));
    }

    /// <summary>Every profile route needs a session.</summary>
    [Theory]
    [InlineData("GET", "/api/auth/me")]
    [InlineData("PATCH", "/api/me")]
    [InlineData("POST", "/api/me/change-password")]
    [InlineData("GET", "/api/me/mfa")]
    [InlineData("POST", "/api/me/sessions/revoke-all")]
    public async Task RoutesRequireASession(string method, string path)
    {
        using var browser = _app.NewBrowser();
        using var response = method switch
        {
            "GET" => await browser.GetAsync(path),
            "PATCH" => await browser.PatchAsync(path, new { }),
            _ => await browser.PostAsync(path, new { }),
        };
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }
}
