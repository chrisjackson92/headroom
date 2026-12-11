// SECURITY-CRITICAL: requires independent review
// A client-supplied X-Forwarded-For must not change the client IP (audit log, per-IP rate limits) unless the
// socket peer is a configured trusted proxy (BLU-002 §3.17, CON-001 §2.6 and §6).
using System.Net;
using System.Net.Http.Json;
using Headroom.Api.Tests.TestSupport;

namespace Headroom.Api.Tests.Pipeline;

/// <summary>Trusted-proxy handling and rate limiting (SPR-001-BE T-005).</summary>
public sealed class ForwardedHeadersAndRateLimitTests
{
    private const string SpoofedIp = "203.0.113.7";

    /// <summary>With no trusted proxies, X-Forwarded-For is ignored.</summary>
    [Fact]
    public async Task SpoofedForwardedForIsIgnoredFromUntrustedPeer()
    {
        await using var factory = new ApiFactory();
        (await ClientIpAsync(factory, SpoofedIp)).ShouldBe(ApiFactory.SocketAddress.ToString());
    }

    /// <summary>With trusted networks configured, a peer outside them still cannot set the client IP.</summary>
    [Fact]
    public async Task SpoofedForwardedForIsIgnoredFromPeerOutsideTrustedNetworks()
    {
        await using var factory = new ApiFactory(new Dictionary<string, string?>
        {
            ["Security:TrustedProxyNetworks:0"] = "192.168.0.0/16",
        });
        (await ClientIpAsync(factory, SpoofedIp)).ShouldBe(ApiFactory.SocketAddress.ToString());
    }

    /// <summary>Positive control: from a trusted proxy network, the forwarded client IP is used.</summary>
    [Fact]
    public async Task ForwardedForIsHonouredFromTrustedProxy()
    {
        await using var factory = new ApiFactory(new Dictionary<string, string?>
        {
            ["Security:TrustedProxyNetworks:0"] = "10.0.0.0/8",
        });
        (await ClientIpAsync(factory, SpoofedIp)).ShouldBe(SpoofedIp);
    }

    /// <summary>The 11th auth-policy request in a minute is 429 with Retry-After and code rate_limited.</summary>
    [Fact]
    public async Task AuthPolicyReturns429WithRetryAfter()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        for (var i = 0; i < 10; i++)
        {
            using var allowed = await GetLimitedAsync(client, forwardedFor: null);
            allowed.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        }

        using var rejected = await GetLimitedAsync(client, forwardedFor: null);
        var problem = await Problem.ReadAsync(rejected);

        rejected.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
        rejected.Headers.RetryAfter.ShouldNotBeNull();
        rejected.Headers.RetryAfter.Delta!.Value.ShouldBeGreaterThan(TimeSpan.Zero);
        problem.Code.ShouldBe("rate_limited");
        problem.ContentType!.MediaType.ShouldBe("application/problem+json");
    }

    /// <summary>Actions without their own policy get "standard": 120 per minute, then 429.</summary>
    [Fact]
    public async Task ActionsWithoutPolicyGetStandardLimit()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        for (var i = 0; i < 120; i++)
        {
            using var allowed = await client.GetAsync(new Uri("/api/test/ok", UriKind.Relative), TestContext.Current.CancellationToken);
            allowed.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        using var rejected = await client.GetAsync(new Uri("/api/test/ok", UriKind.Relative), TestContext.Current.CancellationToken);
        rejected.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
        rejected.Headers.RetryAfter.ShouldNotBeNull();
    }

    /// <summary>Rotating a spoofed X-Forwarded-For does not get a fresh rate-limit partition.</summary>
    [Fact]
    public async Task RotatingSpoofedForwardedForDoesNotBypassRateLimit()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var statuses = new List<HttpStatusCode>();
        for (var i = 0; i < 11; i++)
        {
            using var response = await GetLimitedAsync(client, forwardedFor: $"198.51.100.{i + 1}");
            statuses.Add(response.StatusCode);
        }

        statuses.Count(s => s == HttpStatusCode.TooManyRequests).ShouldBe(1);
        statuses[^1].ShouldBe(HttpStatusCode.TooManyRequests);
    }

    private static async Task<string> ClientIpAsync(ApiFactory factory, string forwardedFor)
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/test/ip");
        request.Headers.Add("X-Forwarded-For", forwardedFor);
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<OkBody>(TestContext.Current.CancellationToken);
        return body!.Value;
    }

    private static Task<HttpResponseMessage> GetLimitedAsync(HttpClient client, string? forwardedFor)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/test/limited");
        if (forwardedFor is not null)
        {
            request.Headers.Add("X-Forwarded-For", forwardedFor);
        }

        return client.SendAsync(request, TestContext.Current.CancellationToken);
    }
}
