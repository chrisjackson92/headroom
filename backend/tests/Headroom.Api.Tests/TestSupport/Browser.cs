using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Net.Http.Headers;

namespace Headroom.Api.Tests.TestSupport;

/// <summary>
/// A browser-like client: keeps cookies, echoes <c>XSRF-TOKEN</c> on unsafe requests, and by default arrives from a
/// fresh client IP each time so the per-IP limiter does not interfere.
/// </summary>
public sealed class Browser : IDisposable
{
    private static int _addresses;
    private readonly HttpClient _client;

    /// <summary>Creates a browser over a test host client that does not handle cookies itself.</summary>
    /// <param name="client">Client with an https base address.</param>
    public Browser(HttpClient client) => _client = client;

    /// <summary>The cookie jar.</summary>
    public Dictionary<string, string> Cookies { get; } = new(StringComparer.Ordinal);

    /// <summary>Raw <c>Set-Cookie</c> values of the last response.</summary>
    public IReadOnlyList<string> LastSetCookies { get; private set; } = [];

    /// <summary>When set, every request comes from this IP.</summary>
    public string? FixedIp { get; set; }

    /// <summary>User-Agent header.</summary>
    public string UserAgent { get; set; } = "Mozilla/5.0 (Windows NT 10.0) Chrome/130.0";

    /// <summary>Sends the antiforgery header on unsafe requests.</summary>
    public bool SendAntiforgery { get; set; } = true;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    /// <summary>A client IP no other request has used.</summary>
    /// <returns>An address in the benchmarking range.</returns>
    public static string NextIp()
    {
        var n = Interlocked.Increment(ref _addresses);
        return string.Create(CultureInfo.InvariantCulture, $"198.18.{(n / 250) % 250}.{(n % 250) + 1}");
    }

    /// <summary>GET.</summary>
    /// <param name="path">Path.</param>
    /// <returns>The response.</returns>
    public Task<HttpResponseMessage> GetAsync(string path) => SendAsync(HttpMethod.Get, path, null, null);

    /// <summary>POST with an optional JSON body, fetching an antiforgery token first if there is none.</summary>
    /// <param name="path">Path.</param>
    /// <param name="body">Body.</param>
    /// <returns>The response.</returns>
    public Task<HttpResponseMessage> PostAsync(string path, object? body = null) => SendAsync(HttpMethod.Post, path, body, null);

    /// <summary>POST with extra request headers.</summary>
    /// <param name="path">Path.</param>
    /// <param name="body">Body.</param>
    /// <param name="headers">Headers to add.</param>
    /// <returns>The response.</returns>
    public Task<HttpResponseMessage> PostAsync(string path, object? body, IReadOnlyDictionary<string, string> headers) =>
        SendAsync(HttpMethod.Post, path, body, headers);

    /// <summary>POST of a body exactly as given (no JSON re-serialization), with optional headers.</summary>
    /// <param name="path">Path.</param>
    /// <param name="rawBody">The body text.</param>
    /// <param name="headers">Headers to add.</param>
    /// <returns>The response.</returns>
    public async Task<HttpResponseMessage> PostRawAsync(string path, string rawBody, IReadOnlyDictionary<string, string>? headers = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(path, UriKind.Relative))
        {
            Content = new StringContent(rawBody, System.Text.Encoding.UTF8, "application/json"),
        };
        foreach (var (name, value) in headers ?? new Dictionary<string, string>())
        {
            request.Headers.Add(name, value);
        }

        request.Headers.Add("X-Forwarded-For", FixedIp ?? NextIp());
        request.Headers.TryAddWithoutValidation("User-Agent", UserAgent);
        return await _client.SendAsync(request, Token);
    }

    /// <summary>PATCH.</summary>
    /// <param name="path">Path.</param>
    /// <param name="body">Body.</param>
    /// <returns>The response.</returns>
    public Task<HttpResponseMessage> PatchAsync(string path, object body) => SendAsync(HttpMethod.Patch, path, body, null);

    /// <summary>DELETE.</summary>
    /// <param name="path">Path.</param>
    /// <param name="body">Optional body.</param>
    /// <returns>The response.</returns>
    public Task<HttpResponseMessage> DeleteAsync(string path, object? body = null) => SendAsync(HttpMethod.Delete, path, body, null);

    /// <summary>Reads a JSON success body.</summary>
    /// <param name="response">Response.</param>
    /// <returns>Root element.</returns>
    public static async Task<JsonElement> JsonAsync(HttpResponseMessage response)
    {
        ArgumentNullException.ThrowIfNull(response);
        return await response.Content.ReadFromJsonAsync<JsonElement>(Token);
    }

    /// <inheritdoc />
    public void Dispose() => _client.Dispose();

    private async Task<HttpResponseMessage> SendAsync(
        HttpMethod method, string path, object? body, IReadOnlyDictionary<string, string>? headers)
    {
        var unsafeMethod = method != HttpMethod.Get;
        if (unsafeMethod && SendAntiforgery && !Cookies.ContainsKey("XSRF-TOKEN"))
        {
            (await SendAsync(HttpMethod.Get, "/api/auth/csrf", null, null)).Dispose();
        }

        using var request = new HttpRequestMessage(method, new Uri(path, UriKind.Relative));
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        foreach (var (name, value) in headers ?? new Dictionary<string, string>())
        {
            request.Headers.Add(name, value);
        }

        request.Headers.Add("X-Forwarded-For", FixedIp ?? NextIp());
        request.Headers.TryAddWithoutValidation("User-Agent", UserAgent);
        if (Cookies.Count > 0)
        {
            request.Headers.Add("Cookie", string.Join("; ", Cookies.Select(c => $"{c.Key}={c.Value}")));
        }

        if (unsafeMethod && SendAntiforgery && Cookies.TryGetValue("XSRF-TOKEN", out var xsrf))
        {
            request.Headers.Add("X-XSRF-TOKEN", Uri.UnescapeDataString(xsrf));
        }

        var response = await _client.SendAsync(request, Token);
        Store(response);
        return response;
    }

    private void Store(HttpResponseMessage response)
    {
        LastSetCookies = response.Headers.TryGetValues("Set-Cookie", out var values) ? values.ToList() : [];
        foreach (var cookie in LastSetCookies.Select(v => SetCookieHeaderValue.Parse(v)))
        {
            var name = cookie.Name.ToString();
            if (cookie.Value.Length == 0 || cookie.Expires < TimeProvider.System.GetUtcNow().AddYears(-1))
            {
                Cookies.Remove(name);
            }
            else
            {
                Cookies[name] = cookie.Value.ToString();
            }
        }
    }
}
