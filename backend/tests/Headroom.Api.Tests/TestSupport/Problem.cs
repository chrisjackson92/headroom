using System.Net.Http.Headers;
using System.Text.Json;

namespace Headroom.Api.Tests.TestSupport;

/// <summary>A parsed RFC 9457 response.</summary>
/// <param name="Json">Root element.</param>
/// <param name="Raw">Raw body.</param>
/// <param name="ContentType">Response media type.</param>
public sealed record Problem(JsonElement Json, string Raw, MediaTypeHeaderValue? ContentType)
{
    /// <summary>The <c>code</c> extension.</summary>
    public string? Code => Json.TryGetProperty("code", out var c) ? c.GetString() : null;

    /// <summary>The <c>traceId</c> extension.</summary>
    public string? TraceId => Json.TryGetProperty("traceId", out var t) ? t.GetString() : null;

    /// <summary>Reads a response body as a problem.</summary>
    /// <param name="response">Response.</param>
    /// <returns>The problem.</returns>
    public static async Task<Problem> ReadAsync(HttpResponseMessage response)
    {
        var raw = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        using var document = JsonDocument.Parse(raw);
        return new Problem(document.RootElement.Clone(), raw, response.Content.Headers.ContentType);
    }
}
