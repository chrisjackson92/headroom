// SECURITY-CRITICAL: requires independent review
// The Pwned Passwords range client (SPR-002-BE T-021, CON-001 §2.5): only a 5-character hash prefix leaves the
// process, and an unreachable service never blocks sign-up.
using System.Net;
using Headroom.Application.Abstractions;
using Headroom.Infrastructure.Security;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Headroom.Api.Tests.Identity;

/// <summary>Breached-password lookup.</summary>
public sealed class PwnedPasswordCheckerTests
{
    // SHA-1("password") = 5BAA61E4C9B93F3F0682250B6CF8331B7EE68FD8, the published example value.
    private const string Prefix = "5BAA6";
    private const string Suffix = "1E4C9B93F3F0682250B6CF8331B7EE68FD8";

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    /// <summary>The request carries the 5-character prefix and nothing else derived from the password.</summary>
    [Fact]
    public async Task OnlyTheHashPrefixLeavesTheProcess()
    {
        var handler = new StubHandler(HttpStatusCode.OK, $"0000000000000000000000000000000000A:3\r\n{Suffix}:42\r\n");

        (await CheckAsync(handler, "password")).ShouldBeTrue();

        var request = handler.Requests.ShouldHaveSingleItem();
        request.Method.ShouldBe(HttpMethod.Get);
        request.RequestUri!.AbsoluteUri.ShouldBe($"https://api.pwnedpasswords.com/range/{Prefix}");
        request.Content.ShouldBeNull();
        var headers = request.Headers.ToString();
        headers.ShouldNotContain(Suffix);
        headers.ShouldNotContain("password", Case.Insensitive);
    }

    /// <summary>Other suffixes, and padding entries with a zero count, are not breaches.</summary>
    [Theory]
    [InlineData("0000000000000000000000000000000000A:3")]
    [InlineData(Suffix + ":0")]
    [InlineData("")]
    public async Task NoRealMatchMeansNotBreached(string body)
    {
        (await CheckAsync(new StubHandler(HttpStatusCode.OK, body), "password")).ShouldBeFalse();
    }

    /// <summary>An error status or a network failure accepts the password (fail open).</summary>
    [Theory]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(null)]
    public async Task FailsOpenWhenTheServiceIsUnreachable(HttpStatusCode? status)
    {
        (await CheckAsync(new StubHandler(status, Suffix + ":42"), "password")).ShouldBeFalse();
    }

    /// <summary>The registered client, with its resilience handler, also fails open and sends the padding header.</summary>
    [Fact]
    public async Task RegisteredClientFailsOpen()
    {
        var handler = new StubHandler(null, string.Empty);
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddPwnedPasswordCheck().ConfigurePrimaryHttpMessageHandler(() => handler);
        await using var provider = services.BuildServiceProvider();

        var breached = await provider.GetRequiredService<IPwnedPasswordChecker>().IsBreachedAsync("password", Token);

        breached.ShouldBeFalse();
        handler.Requests.ShouldNotBeEmpty();
        handler.Requests[0].Headers.GetValues("Add-Padding").ShouldBe(["true"]);
    }

    /// <summary>A caller that cancels gets cancellation, not "not breached".</summary>
    [Fact]
    public async Task CancellationIsNotSwallowed()
    {
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();
        using var client = new HttpClient(new StubHandler(HttpStatusCode.OK, string.Empty));
        client.BaseAddress = PwnedPasswordChecker.BaseAddress;
        var checker = new PwnedPasswordChecker(client, NullLogger<PwnedPasswordChecker>.Instance);

        await Should.ThrowAsync<OperationCanceledException>(() => checker.IsBreachedAsync("password", cancelled.Token));
    }

    private static async Task<bool> CheckAsync(StubHandler handler, string password)
    {
        using var client = new HttpClient(handler);
        client.BaseAddress = PwnedPasswordChecker.BaseAddress;
        return await new PwnedPasswordChecker(client, NullLogger<PwnedPasswordChecker>.Instance).IsBreachedAsync(password, Token);
    }

    private sealed class StubHandler(HttpStatusCode? status, string body) : HttpMessageHandler
    {
        public List<HttpRequestMessage> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Requests.Add(request);
            return status is { } code
                ? Task.FromResult(new HttpResponseMessage(code) { Content = new StringContent(body) })
                : throw new HttpRequestException("unreachable");
        }
    }
}
