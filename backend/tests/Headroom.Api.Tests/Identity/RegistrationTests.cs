// SECURITY-CRITICAL: requires independent review
// Registration and confirmation without account enumeration (SPR-002-BE T-021, CON-001 §2.5).
using System.Net;
using Headroom.Api.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;

namespace Headroom.Api.Tests.Identity;

/// <summary>Sign-up flows.</summary>
public sealed class RegistrationTests(ApiDatabase database) : IAsyncLifetime
{
    private readonly IdentityApp _app = new(database);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    /// <inheritdoc />
    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    /// <inheritdoc />
    public ValueTask DisposeAsync() => _app.DisposeAsync();

    /// <summary>A new account is unconfirmed until its link is used, and the link works once.</summary>
    [Fact]
    public async Task RegisterConfirmThenSignIn()
    {
        var email = IdentityApp.NewEmail();
        using var browser = _app.NewBrowser();
        (await RegisterAsync(browser, email)).Dispose();

        using var early = await IdentityApp.LoginAsync(browser, email);
        early.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await Problem.ReadAsync(early)).Code.ShouldBe("email_unconfirmed");

        var message = _app.Mail.To(email).ShouldHaveSingleItem();
        message.TextBody.ShouldNotContain("Test User", Case.Sensitive, "no user-supplied text in mail");
        message.HtmlBody.ShouldNotContain("Test User");
        var link = IdentityApp.LinkQuery(message);
        var body = new { userId = link["userId"], token = link["token"] };

        using var confirmed = await browser.PostAsync("/api/auth/confirm-email", body);
        confirmed.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        using var again = await browser.PostAsync("/api/auth/confirm-email", body);
        again.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await Problem.ReadAsync(again)).Code.ShouldBe("invalid_token");

        using var login = await IdentityApp.LoginAsync(browser, email);
        login.StatusCode.ShouldBe(HttpStatusCode.OK);
        var me = (await Browser.JsonAsync(login)).GetProperty("user");
        me.GetProperty("email").GetString().ShouldBe(email);
        me.GetProperty("emailConfirmed").GetBoolean().ShouldBeTrue();
        me.GetProperty("budgetWizardCompleted").GetBoolean().ShouldBeFalse();
    }

    /// <summary>Registering a taken address answers identically and tells only the owner, by email.</summary>
    [Fact]
    public async Task ExistingAddressIsNotRevealed()
    {
        var (email, userId) = await _app.CreateUserAsync();
        var hashBefore = (await _app.UserRowAsync(userId)).PasswordHash;

        using var browser = _app.NewBrowser();
        using var fresh = await RegisterAsync(browser, IdentityApp.NewEmail());
        using var taken = await RegisterAsync(browser, email.ToUpperInvariant(), "another long password");

        taken.StatusCode.ShouldBe(fresh.StatusCode);
        (await taken.Content.ReadAsStringAsync(Token)).ShouldBe(await fresh.Content.ReadAsStringAsync(Token));
        _app.Mail.LastTo(email).Subject.ShouldContain("already have");
        (await _app.UserRowAsync(userId)).PasswordHash.ShouldBe(hashBefore);
        var normalized = email.ToUpperInvariant();
        await using var db = _app.Db();
        (await db.Users.CountAsync(u => u.NormalizedEmail == normalized, Token)).ShouldBe(1);
    }

    /// <summary>Resend sends only to unconfirmed accounts, with one response for every address.</summary>
    [Fact]
    public async Task ResendConfirmationIsSilentAboutAccounts()
    {
        var (confirmed, _) = await _app.CreateUserAsync();
        var pending = IdentityApp.NewEmail();
        var unknown = IdentityApp.NewEmail();
        using var browser = _app.NewBrowser();
        (await RegisterAsync(browser, pending)).Dispose();
        var confirmedMail = _app.Mail.To(confirmed).Count;

        var bodies = new List<string>();
        foreach (var email in new[] { confirmed, pending, unknown })
        {
            using var response = await browser.PostAsync("/api/auth/resend-confirmation", new { email });
            response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
            bodies.Add(await response.Content.ReadAsStringAsync(Token));
        }

        bodies.Distinct().ShouldHaveSingleItem();
        _app.Mail.To(confirmed).Count.ShouldBe(confirmedMail);
        _app.Mail.To(pending).Count.ShouldBe(2);
        _app.Mail.To(unknown).ShouldBeEmpty();
    }

    /// <summary>Resend is limited like the other anonymous auth routes: the 11th request in a minute is 429.</summary>
    [Fact]
    public async Task ResendConfirmationIsRateLimited()
    {
        using var browser = _app.NewBrowser();
        (await browser.GetAsync("/api/auth/csrf")).Dispose();
        browser.FixedIp = Browser.NextIp();
        var email = IdentityApp.NewEmail();

        for (var i = 0; i < 10; i++)
        {
            using var allowed = await browser.PostAsync("/api/auth/resend-confirmation", new { email });
            allowed.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        }

        using var limited = await browser.PostAsync("/api/auth/resend-confirmation", new { email });
        limited.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
        limited.Headers.RetryAfter.ShouldNotBeNull();
        (await Problem.ReadAsync(limited)).Code.ShouldBe("rate_limited");
    }

    /// <summary>A breached password is refused with a field error and no account is created.</summary>
    [Fact]
    public async Task BreachedPasswordIsRejected()
    {
        var email = IdentityApp.NewEmail();
        using var browser = _app.NewBrowser();
        using var response = await RegisterAsync(browser, email, FakeBreachList.Breached);

        response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        var problem = await Problem.ReadAsync(response);
        problem.Json.GetProperty("errors").TryGetProperty("password", out _).ShouldBeTrue(problem.Raw);
        _app.Mail.To(email).ShouldBeEmpty();
    }

    /// <summary>Each invalid field is reported under its camelCase name.</summary>
    [Theory]
    [InlineData("not-an-email", IdentityApp.Password, "Name", "Europe/Berlin", "email")]
    [InlineData("a@example.test", "short", "Name", "Europe/Berlin", "password")]
    [InlineData("a@example.test", IdentityApp.Password, " ", "Europe/Berlin", "displayName")]
    [InlineData("a@example.test", IdentityApp.Password, "Name", "Mars/Olympus", "timeZone")]
    public async Task InvalidFieldsAre422(string email, string password, string displayName, string timeZone, string field)
    {
        using var browser = _app.NewBrowser();
        using var response = await browser.PostAsync("/api/auth/register", new { email, password, displayName, timeZone });

        response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        var problem = await Problem.ReadAsync(response);
        problem.Json.GetProperty("errors").TryGetProperty(field, out _).ShouldBeTrue(problem.Raw);
    }

    /// <summary>A tampered or unknown confirmation is 400.</summary>
    [Fact]
    public async Task BadConfirmationTokenIs400()
    {
        var email = IdentityApp.NewEmail();
        using var browser = _app.NewBrowser();
        (await RegisterAsync(browser, email)).Dispose();
        var userId = IdentityApp.LinkQuery(_app.Mail.LastTo(email))["userId"];

        foreach (var body in new[]
        {
            new { userId, token = "AAAA" },
            new { userId, token = "not base64url!" },
            new { userId = Guid.NewGuid().ToString(), token = "AAAA" },
        })
        {
            using var response = await browser.PostAsync("/api/auth/confirm-email", body);
            response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
            (await Problem.ReadAsync(response)).Code.ShouldBe("invalid_token");
        }
    }

    private static Task<HttpResponseMessage> RegisterAsync(Browser browser, string email, string password = IdentityApp.Password) =>
        browser.PostAsync("/api/auth/register", new { email, password, displayName = "Test User", timeZone = "Europe/Berlin" });
}
