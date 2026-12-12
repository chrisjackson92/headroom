// SECURITY-CRITICAL: requires independent review
// The CON-002 §1–§4 and §12 route table: who may call each route and which rate limit it has. A route that becomes
// anonymous, or loses its policy, fails here.
using System.Net;
using Headroom.Api.Tests.TestSupport;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Headroom.Api.Tests.Contract;

/// <summary>Auth and rate-limit metadata of the identity, connection, account and webhook routes.</summary>
public sealed class RouteContractTests
{
    private const string Anon = "anon";
    private const string User = "user";
    private const string NotDemo = "notDemo";

    private static readonly (string Method, string Path, string Auth, string Limit)[] Table =
    [
        ("GET", "api/auth/csrf", Anon, "standard"),
        ("POST", "api/auth/register", Anon, "auth"),
        ("POST", "api/auth/confirm-email", Anon, "auth"),
        ("POST", "api/auth/resend-confirmation", Anon, "auth"),
        ("POST", "api/auth/login", Anon, "auth"),
        ("POST", "api/auth/login/mfa", Anon, "auth"),
        ("POST", "api/auth/logout", User, "standard"),
        ("GET", "api/auth/me", User, "standard"),
        ("POST", "api/auth/forgot-password", Anon, "auth"),
        ("POST", "api/auth/reset-password", Anon, "auth"),
        ("PATCH", "api/me", User, "standard"),
        ("POST", "api/me/change-password", NotDemo, "standard"),
        ("GET", "api/me/mfa", User, "standard"),
        ("POST", "api/me/mfa/setup", NotDemo, "standard"),
        ("POST", "api/me/mfa/enable", NotDemo, "standard"),
        ("POST", "api/me/mfa/disable", NotDemo, "standard"),
        ("POST", "api/me/mfa/recovery-codes", NotDemo, "standard"),
        ("POST", "api/me/sessions/revoke-all", User, "standard"),
        ("GET", "api/me/security-events", User, "standard"),
        ("DELETE", "api/me", NotDemo, "standard"),
        ("GET", "api/connections", User, "standard"),
        ("POST", "api/connections/link-token", User, "standard"),
        ("POST", "api/connections/exchange", User, "standard"),
        ("POST", "api/connections/{id:guid}/sync", User, "sync"),
        ("POST", "api/connections/{id:guid}/reconnected", User, "standard"),
        ("DELETE", "api/connections/{id:guid}", User, "standard"),
        ("GET", "api/accounts", User, "standard"),
        ("GET", "api/accounts/{id:guid}", User, "standard"),
        ("PATCH", "api/accounts/{id:guid}", User, "standard"),
        ("GET", "api/net-worth", User, "standard"),
        ("GET", "api/net-worth/history", User, "standard"),
        ("POST", "api/webhooks/plaid", Anon, "none"),
    ];

    /// <summary>The identity routes are exactly the table, with its auth and rate-limit policies.</summary>
    [Fact]
    public async Task IdentityRoutesMatchTheContractTable()
    {
        await using var factory = new ApiFactory(includeTestEndpoints: false);
        var actual = factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(e => IsIdentityRoute(e.RoutePattern.RawText))
            .Select(Describe)
            .Order(StringComparer.Ordinal)
            .ToList();

        var expected = Table.Select(r => $"{r.Method} {r.Path} {r.Auth} {r.Limit}").Order(StringComparer.Ordinal).ToList();
        actual.ShouldBe(expected);
    }

    /// <summary>Every non-anonymous identity route answers 401 problem without a session, never a redirect.</summary>
    [Fact]
    public async Task ProtectedRoutesAnswer401WithoutASession()
    {
        await using var factory = new ApiFactory(includeTestEndpoints: false);
        using var client = factory.CreateClient();

        foreach (var route in Table.Where(r => r.Auth != Anon))
        {
            using var request = new HttpRequestMessage(new HttpMethod(route.Method), "/" + route.Path.Replace("{id:guid}", Guid.NewGuid().ToString()));
            using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
            var problem = await Problem.ReadAsync(response);

            response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized, route.Path);
            response.Headers.Location.ShouldBeNull(route.Path);
            problem.Code.ShouldBe("unauthenticated", route.Path);
        }
    }

    private static readonly string[] Prefixes =
        ["api/auth", "api/me", "api/connections", "api/accounts", "api/net-worth", "api/webhooks"];

    private static bool IsIdentityRoute(string? pattern) =>
        pattern is not null
        && Prefixes.Any(prefix => pattern == prefix || pattern.StartsWith(prefix + "/", StringComparison.Ordinal));

    private static string Describe(RouteEndpoint endpoint)
    {
        var method = endpoint.Metadata.GetMetadata<HttpMethodMetadata>()!.HttpMethods.Single();
        var policy = endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>().Select(a => a.Policy).LastOrDefault(p => p is not null);
        var auth = endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null ? Anon : policy ?? User;
        var limit = endpoint.Metadata.GetMetadata<DisableRateLimitingAttribute>() is not null
            ? "none"
            : endpoint.Metadata.GetMetadata<EnableRateLimitingAttribute>()!.PolicyName;
        return $"{method} {endpoint.RoutePattern.RawText} {auth} {limit}";
    }
}
