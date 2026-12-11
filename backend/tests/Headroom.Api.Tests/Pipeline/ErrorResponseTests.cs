using System.Net;
using System.Text;
using Headroom.Api.Tests.TestSupport;

namespace Headroom.Api.Tests.Pipeline;

/// <summary>CON-001 §3 error envelope (SPR-001-BE T-005).</summary>
public sealed class ErrorResponseTests : IAsyncLifetime
{
    private readonly ApiFactory _factory = new();
    private HttpClient _client = null!;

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

    /// <summary>An unhandled exception is a generic 500 problem: no exception text, type, or stack trace.</summary>
    [Fact]
    public async Task UnhandledExceptionIsGeneric500Problem()
    {
        using var response = await _client.GetAsync(new Uri("/api/test/boom", UriKind.Relative), TestContext.Current.CancellationToken);
        var problem = await Problem.ReadAsync(response);

        response.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
        problem.ContentType!.MediaType.ShouldBe("application/problem+json");
        problem.Code.ShouldBe("internal_error");
        problem.TraceId.ShouldNotBeNullOrWhiteSpace();
        problem.Json.GetProperty("type").GetString().ShouldBe("https://headroom.app/errors/internal_error");
        problem.Json.GetProperty("status").GetInt32().ShouldBe(500);
        problem.Raw.ShouldNotContain("hunter2");
        problem.Raw.ShouldNotContain(nameof(InvalidOperationException));
        problem.Raw.ShouldNotContain("TestEndpointsController");
        problem.Json.TryGetProperty("exception", out _).ShouldBeFalse();
    }

    /// <summary>Unknown /api paths are a 404 problem, not the SPA shell.</summary>
    [Fact]
    public async Task UnknownApiPathIs404Problem()
    {
        using var response = await _client.GetAsync(new Uri("/api/nope", UriKind.Relative), TestContext.Current.CancellationToken);
        var problem = await Problem.ReadAsync(response);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        problem.ContentType!.MediaType.ShouldBe("application/problem+json");
        problem.Code.ShouldBe("not_found");
        problem.Json.GetProperty("instance").GetString().ShouldBe("/api/nope");
    }

    /// <summary>Malformed JSON is 400 bad_request.</summary>
    [Fact]
    public async Task MalformedJsonIs400BadRequest()
    {
        using var body = new StringContent("{\"name\":", Encoding.UTF8, "application/json");
        using var response = await _client.PostAsync(new Uri("/api/test/validate", UriKind.Relative), body, TestContext.Current.CancellationToken);
        var problem = await Problem.ReadAsync(response);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        problem.Code.ShouldBe("bad_request");
    }

    /// <summary>Field errors are 422 validation_failed keyed by camelCase JSON path.</summary>
    [Fact]
    public async Task FieldErrorsAre422ValidationFailed()
    {
        using var body = new StringContent("{\"name\":\"far too long a name\",\"count\":9}", Encoding.UTF8, "application/json");
        using var response = await _client.PostAsync(new Uri("/api/test/validate", UriKind.Relative), body, TestContext.Current.CancellationToken);
        var problem = await Problem.ReadAsync(response);

        response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        problem.Code.ShouldBe("validation_failed");
        problem.Json.GetProperty("type").GetString().ShouldBe("https://headroom.app/errors/validation");
        var errors = problem.Json.GetProperty("errors");
        errors.TryGetProperty("name", out _).ShouldBeTrue(problem.Raw);
        errors.TryGetProperty("count", out _).ShouldBeTrue(problem.Raw);
    }

    /// <summary>A valid body passes validation.</summary>
    [Fact]
    public async Task ValidBodyPasses()
    {
        using var body = new StringContent("{\"name\":\"ok\",\"count\":2}", Encoding.UTF8, "application/json");
        using var response = await _client.PostAsync(new Uri("/api/test/validate", UriKind.Relative), body, TestContext.Current.CancellationToken);
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }
}
