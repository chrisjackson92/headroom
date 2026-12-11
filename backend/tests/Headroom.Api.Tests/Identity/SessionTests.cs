// SECURITY-CRITICAL: requires independent review
// Cookie attributes, antiforgery and session lifetime (SPR-002-BE T-019, CON-001 §2.1-§2.2).
using System.Net;
using Headroom.Api.Tests.TestSupport;
using Microsoft.Net.Http.Headers;

namespace Headroom.Api.Tests.Identity;

/// <summary>Session and CSRF behaviour.</summary>
public sealed class SessionTests(ApiDatabase database) : IAsyncLifetime
{
    private readonly IdentityApp _app = new(database);

    /// <inheritdoc />
    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    /// <inheritdoc />
    public ValueTask DisposeAsync() => _app.DisposeAsync();

    /// <summary>The session cookie is HttpOnly; XSRF-TOKEN is readable; both are Secure and SameSite=Strict.</summary>
    [Fact]
    public async Task CookieAttributesFollowTheContract()
    {
        var (email, _) = await _app.CreateUserAsync();
        using var browser = _app.NewBrowser();
        using var response = await IdentityApp.LoginAsync(browser, email);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var cookies = browser.LastSetCookies.Select(v => SetCookieHeaderValue.Parse(v)).ToList();
        var session = cookies.Single(c => c.Name == "__Host-hr_session");
        session.HttpOnly.ShouldBeTrue();
        session.Secure.ShouldBeTrue();
        session.SameSite.ShouldBe(Microsoft.Net.Http.Headers.SameSiteMode.Strict);
        session.Path.ToString().ShouldBe("/");
        session.Domain.HasValue.ShouldBeFalse();
        session.Expires.ShouldBeNull("a browser-session cookie");

        var xsrf = cookies.Last(c => c.Name == "XSRF-TOKEN");
        xsrf.HttpOnly.ShouldBeFalse();
        xsrf.Secure.ShouldBeTrue();
        xsrf.SameSite.ShouldBe(Microsoft.Net.Http.Headers.SameSiteMode.Strict);
    }

    /// <summary>The antiforgery state cookie is HttpOnly, Secure and SameSite=Strict, and GET csrf answers 204.</summary>
    [Fact]
    public async Task CsrfEndpointIssuesBothCookies()
    {
        using var browser = _app.NewBrowser();
        using var response = await browser.GetAsync("/api/auth/csrf");
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var cookies = browser.LastSetCookies.Select(v => SetCookieHeaderValue.Parse(v)).ToList();
        var state = cookies.Single(c => c.Name == "__Host-hr_csrf");
        state.HttpOnly.ShouldBeTrue();
        state.Secure.ShouldBeTrue();
        state.SameSite.ShouldBe(Microsoft.Net.Http.Headers.SameSiteMode.Strict);
        cookies.Single(c => c.Name == "XSRF-TOKEN").HttpOnly.ShouldBeFalse();
    }

    /// <summary>State changes without the header, or with another identity's token, are 400.</summary>
    [Fact]
    public async Task UnsafeRequestsNeedTheCurrentAntiforgeryToken()
    {
        var (email, _) = await _app.CreateUserAsync();
        using var browser = _app.NewBrowser();
        (await browser.GetAsync("/api/auth/csrf")).Dispose();
        var anonymousToken = browser.Cookies["XSRF-TOKEN"];
        (await IdentityApp.LoginAsync(browser, email)).Dispose();

        browser.SendAntiforgery = false;
        using var missing = await browser.PostAsync("/api/auth/logout");
        missing.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await Problem.ReadAsync(missing)).Code.ShouldBe("bad_request");

        browser.SendAntiforgery = true;
        var current = browser.Cookies["XSRF-TOKEN"];
        current.ShouldNotBe(anonymousToken);
        browser.Cookies["XSRF-TOKEN"] = anonymousToken;
        using var stale = await browser.PostAsync("/api/auth/logout");
        stale.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        browser.Cookies["XSRF-TOKEN"] = current;
        using var valid = await browser.PostAsync("/api/auth/logout");
        valid.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        browser.Cookies.ContainsKey("__Host-hr_session").ShouldBeFalse();
    }

    /// <summary>Webhooks are authenticated by signature, so they are not asked for a token.</summary>
    [Fact]
    public async Task WebhookPathsAreExemptFromAntiforgery()
    {
        using var browser = _app.NewBrowser();
        browser.SendAntiforgery = false;
        using var webhook = await browser.PostAsync("/api/webhooks/none", new { });
        webhook.StatusCode.ShouldNotBe(HttpStatusCode.BadRequest);
    }

    /// <summary>Activity keeps a session alive; 30 idle minutes end it and the stale cookie is cleared.</summary>
    [Fact]
    public async Task SessionExpiresAfterThirtyIdleMinutes()
    {
        var (email, _) = await _app.CreateUserAsync();
        using var browser = await _app.SignInAsync(email);

        for (var i = 0; i < 3; i++)
        {
            _app.Clock.Advance(TimeSpan.FromMinutes(29));
            (await StatusAsync(browser)).ShouldBe(HttpStatusCode.OK);
        }

        _app.Clock.Advance(TimeSpan.FromMinutes(31));
        (await StatusAsync(browser)).ShouldBe(HttpStatusCode.Unauthorized);
        browser.Cookies.ContainsKey("__Host-hr_session").ShouldBeFalse();

        // The antiforgery token issued with that 401 lets the user sign straight back in.
        using var again = await IdentityApp.LoginAsync(browser, email);
        again.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    /// <summary>No amount of activity extends a session past 12 hours.</summary>
    [Fact]
    public async Task SessionEndsTwelveHoursAfterSignIn()
    {
        var (email, _) = await _app.CreateUserAsync();
        using var browser = await _app.SignInAsync(email);

        for (var minutes = 20; minutes < 12 * 60; minutes += 20)
        {
            _app.Clock.Advance(TimeSpan.FromMinutes(20));
            (await StatusAsync(browser)).ShouldBe(HttpStatusCode.OK, $"after {minutes} minutes");
        }

        _app.Clock.Advance(TimeSpan.FromMinutes(21));
        (await StatusAsync(browser)).ShouldBe(HttpStatusCode.Unauthorized);
    }

    private static async Task<HttpStatusCode> StatusAsync(Browser browser)
    {
        using var response = await browser.GetAsync("/api/auth/me");
        return response.StatusCode;
    }
}
