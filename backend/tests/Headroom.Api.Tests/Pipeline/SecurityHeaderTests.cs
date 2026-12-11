using System.Text;
using Headroom.Api.Tests.TestSupport;

namespace Headroom.Api.Tests.Pipeline;

/// <summary>CON-001 §5 headers on every response, including errors (SPR-001-BE T-005).</summary>
public sealed class SecurityHeaderTests : IAsyncLifetime
{
    private const string ExpectedCsp =
        "default-src 'self'; script-src 'self' https://cdn.plaid.com; frame-src https://cdn.plaid.com; "
        + "connect-src 'self' https://*.plaid.com; img-src 'self' data:; style-src 'self' 'unsafe-inline'; "
        + "frame-ancestors 'none'; base-uri 'self'; form-action 'self'";

    private readonly ApiFactory _factory = new();
    private HttpClient _client = null!;

    /// <summary>One request per status class.</summary>
    public static TheoryData<string, string, int> Requests() => new()
    {
        { "GET", "/api/test/ok", 200 },
        { "GET", "/api/nope", 404 },
        { "POST", "/api/test/validate", 422 },
        { "GET", "/api/test/boom", 500 },
    };

    /// <inheritdoc />
    public ValueTask InitializeAsync()
    {
        _client = _factory.CreateClient();
        return ValueTask.CompletedTask;
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        _client.Dispose();
        await _factory.DisposeAsync();
    }

    /// <summary>All headers are present with the exact values.</summary>
    /// <param name="method">HTTP method.</param>
    /// <param name="path">Path.</param>
    /// <param name="expectedStatus">Expected status.</param>
    [Theory]
    [MemberData(nameof(Requests))]
    public async Task HeadersArePresentOnEveryStatus(string method, string path, int expectedStatus)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), path);
        if (method == "POST")
        {
            request.Content = new StringContent("{\"count\":0}", Encoding.UTF8, "application/json");
        }

        using var response = await _client.SendAsync(request, TestContext.Current.CancellationToken);

        ((int)response.StatusCode).ShouldBe(expectedStatus);
        Header(response, "Content-Security-Policy").ShouldBe(ExpectedCsp);
        Header(response, "X-Content-Type-Options").ShouldBe("nosniff");
        Header(response, "Referrer-Policy").ShouldBe("strict-origin-when-cross-origin");
        Header(response, "Permissions-Policy").ShouldBe("camera=(), microphone=(), geolocation=()");
        Header(response, "Cache-Control").ShouldBe("no-store");
        response.Headers.Contains("Strict-Transport-Security").ShouldBeFalse("HSTS is Production-only");
    }

    private static string? Header(HttpResponseMessage response, string name) =>
        response.Headers.TryGetValues(name, out var values) || response.Content.Headers.TryGetValues(name, out values)
            ? string.Join(", ", values)
            : null;
}
