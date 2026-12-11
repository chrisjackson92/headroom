using System.Net;
using Headroom.Api.Tests.TestSupport;
using Headroom.Infrastructure.Observability;
using Serilog.Events;
using Serilog.Formatting.Compact;

namespace Headroom.Api.Tests.Pipeline;

/// <summary>GOV-006 logging: redaction, request log shape, and trace correlation (SPR-001-BE T-006).</summary>
public sealed class ObservabilityTests : IAsyncLifetime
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

    /// <summary>Sensitive properties are redacted, top-level and inside destructured objects.</summary>
    [Fact]
    public async Task SensitivePropertiesAreRedacted()
    {
        using var response = await _client.GetAsync(new Uri("/api/test/log", UriKind.Relative), TestContext.Current.CancellationToken);
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var login = _factory.Logs.Events.Single(e => e.MessageTemplate.Text.StartsWith("Login", StringComparison.Ordinal));
        Scalar(login, "Email").ShouldBe("user@example.com");
        Scalar(login, "Password").ShouldBe(SensitiveData.Redacted);
        Scalar(login, "AccessToken").ShouldBe(SensitiveData.Redacted);

        var body = _factory.Logs.Events.Single(e => e.MessageTemplate.Text.StartsWith("Body", StringComparison.Ordinal));
        var structure = body.Properties["Body"].ShouldBeOfType<StructureValue>();
        Member(structure, "Name").ShouldBe("Alice");
        Member(structure, "Password").ShouldBe(SensitiveData.Redacted);
        var nested = structure.Properties.Single(p => p.Name == "Nested").Value.ShouldBeOfType<StructureValue>();
        Member(nested, "ClientSecret").ShouldBe(SensitiveData.Redacted);
        Member(nested, "Label").ShouldBe("visible");

        var rendered = Render(login) + Render(body);
        rendered.ShouldNotContain("hunter2");
        rendered.ShouldNotContain("access-sandbox-123");
        rendered.ShouldNotContain("secret-abc");
    }

    /// <summary>One request log line: method, route template, status, elapsed, TraceId; never query values.</summary>
    [Fact]
    public async Task RequestLogHasRouteTemplateAndNoQueryString()
    {
        using var response = await _client.GetAsync(new Uri("/api/test/ok?token=query-value-xyz", UriKind.Relative), TestContext.Current.CancellationToken);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var line = RequestLogFor("api/test/ok");
        Scalar(line, "RequestMethod").ShouldBe("GET");
        Scalar(line, "StatusCode").ShouldBe(200);
        line.Properties.ContainsKey("Elapsed").ShouldBeTrue();
        Scalar(line, "TraceId").ShouldNotBeNull();
        Render(line).ShouldNotContain("query-value-xyz");
    }

    /// <summary>The problem traceId equals the TraceId on the request and error log lines.</summary>
    [Fact]
    public async Task ProblemTraceIdEqualsLogTraceId()
    {
        using var response = await _client.GetAsync(new Uri("/api/test/boom", UriKind.Relative), TestContext.Current.CancellationToken);
        var problem = await Problem.ReadAsync(response);

        problem.TraceId.ShouldNotBeNullOrWhiteSpace();
        Scalar(RequestLogFor("api/test/boom"), "TraceId").ShouldBe(problem.TraceId);
        var errors = _factory.Logs.Events
            .Where(e => e.Exception?.Message.Contains(TestEndpointsController.SecretExceptionText, StringComparison.Ordinal) == true)
            .ToList();
        errors.ShouldContain(e => e.Level == LogEventLevel.Error
            && Equals(Scalar(e, "SourceContext"), "Headroom.Api.Errors.HeadroomExceptionHandler"));
        errors.ShouldAllBe(e => Equals(Scalar(e, "TraceId"), problem.TraceId));
    }

    private LogEvent RequestLogFor(string routeTemplate) =>
        _factory.Logs.Events.Single(e =>
            e.MessageTemplate.Text.StartsWith("HTTP ", StringComparison.Ordinal)
            && Equals(Scalar(e, "RouteTemplate"), routeTemplate));

    private static object? Scalar(LogEvent logEvent, string name) =>
        logEvent.Properties.TryGetValue(name, out var value) ? (value as ScalarValue)?.Value : null;

    private static object? Member(StructureValue structure, string name) =>
        (structure.Properties.Single(p => p.Name == name).Value as ScalarValue)?.Value;

    private static string Render(LogEvent logEvent)
    {
        using var writer = new StringWriter();
        new RenderedCompactJsonFormatter().Format(logEvent, writer);
        return writer.ToString();
    }
}
