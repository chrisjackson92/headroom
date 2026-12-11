using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using Headroom.Api.Tests.TestSupport;

namespace Headroom.Api.Tests.Pipeline;

/// <summary>SPA hosting (CON-001 §1, GOV-008 A-1) and OpenAPI drift (BLU-003 §6), SPR-001-BE T-007.</summary>
public sealed class SpaAndOpenApiTests : IDisposable
{
    private const string ShellMarker = "<!-- headroom-spa-shell-test -->";

    private readonly string _webRoot = Directory.CreateTempSubdirectory("headroom-webroot-").FullName;

    /// <summary>Creates a web root holding a marked index.html.</summary>
    public SpaAndOpenApiTests() =>
        File.WriteAllText(Path.Combine(_webRoot, "index.html"), $"<!doctype html><html><body>{ShellMarker}</body></html>");

    /// <inheritdoc />
    public void Dispose() => Directory.Delete(_webRoot, recursive: true);

    /// <summary>Client routes get the SPA shell.</summary>
    /// <param name="path">A client-side route.</param>
    [Theory]
    [InlineData("/accounts/123")]
    [InlineData("/")]
    [InlineData("/budget/2026-12")]
    public async Task ClientRoutesServeIndexHtml(string path)
    {
        await using var factory = new ApiFactory(webRoot: _webRoot);
        using var client = factory.CreateClient();
        using var response = await client.GetAsync(new Uri(path, UriKind.Relative), TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("text/html");
        (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).ShouldContain(ShellMarker);
    }

    /// <summary>Unknown /api and /health paths are Problem JSON, never the SPA shell.</summary>
    /// <param name="path">An unknown server path.</param>
    [Theory]
    [InlineData("/api/nope")]
    [InlineData("/api/accounts/123/nope")]
    [InlineData("/health/nope")]
    public async Task UnknownServerPathsAreProblemJsonNotHtml(string path)
    {
        await using var factory = new ApiFactory(webRoot: _webRoot);
        using var client = factory.CreateClient();
        using var response = await client.GetAsync(new Uri(path, UriKind.Relative), TestContext.Current.CancellationToken);
        var problem = await Problem.ReadAsync(response);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        problem.ContentType!.MediaType.ShouldBe("application/problem+json");
        problem.Code.ShouldBe("not_found");
        problem.Raw.ShouldNotContain(ShellMarker);
    }

    /// <summary>The runtime document equals the committed backend/openapi.json.</summary>
    [Fact]
    public async Task RuntimeOpenApiMatchesCommittedDocument()
    {
        await using var factory = new ApiFactory(includeTestEndpoints: false);
        using var client = factory.CreateClient();
        var runtime = await client.GetStringAsync(new Uri("/openapi/v1.json", UriKind.Relative), TestContext.Current.CancellationToken);
        var committed = await File.ReadAllTextAsync(CommittedDocumentPath(), TestContext.Current.CancellationToken);

        Normalize(runtime).ShouldBe(
            Normalize(committed),
            "backend/openapi.json is stale: build backend/src/Headroom.Api to regenerate it and commit the result.");
    }

    /// <summary>The health routes are in the document with their plain-text responses (CON-002 §14).</summary>
    /// <param name="path">A health route.</param>
    /// <param name="statuses">The documented status codes, comma separated.</param>
    [Theory]
    [InlineData("/health/live", "200")]
    [InlineData("/health/ready", "200,503")]
    public async Task OpenApiDocumentsHealthRoutes(string path, string statuses)
    {
        await using var factory = new ApiFactory(includeTestEndpoints: false);
        using var client = factory.CreateClient();
        var document = JsonNode.Parse(
            await client.GetStringAsync(new Uri("/openapi/v1.json", UriKind.Relative), TestContext.Current.CancellationToken))!;

        var responses = document["paths"]![path].ShouldNotBeNull()["get"]!["responses"]!.AsObject();

        responses.Select(r => r.Key).ShouldBe(statuses.Split(','));
        foreach (var (_, response) in responses)
        {
            response!["content"]!["text/plain"]!["schema"]!["type"]!.GetValue<string>().ShouldBe("string");
        }
    }

    private static string Normalize(string json) =>
        JsonNode.Parse(json)!.ToJsonString(new JsonSerializerOptions { WriteIndented = true });

    private static string CommittedDocumentPath()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            var candidate = Path.Combine(dir.FullName, "backend", "openapi.json");
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        throw new FileNotFoundException("backend/openapi.json not found above the test output directory.");
    }
}
