using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Logging;

namespace Headroom.Api.Tests.TestSupport;

/// <summary>Test-only endpoints, added to the host through an application part. Never shipped.</summary>
[ApiController]
[AllowAnonymous]
[Route("api/test")]
public sealed partial class TestEndpointsController(ILogger<TestEndpointsController> logger) : ControllerBase
{
    /// <summary>Text of the exception thrown by <see cref="Boom"/>; must never reach a client.</summary>
    public const string SecretExceptionText = "db password is hunter2 at Server=prod";

    /// <summary>A plain 200.</summary>
    /// <returns>A small object.</returns>
    [HttpGet("ok")]
    public IActionResult Fine() => Ok(new OkBody("ok"));

    /// <summary>Throws an unhandled exception.</summary>
    /// <returns>Never returns.</returns>
    [HttpGet("boom")]
    public IActionResult Boom() => throw new InvalidOperationException($"{SecretExceptionText} ({Request.Method})");

    /// <summary>Model validation target.</summary>
    /// <param name="request">Body.</param>
    /// <returns>204 when valid.</returns>
    [HttpPost("validate")]
    public IActionResult Validate(SampleRequest request) => NoContent();

    /// <summary>The client IP as the app sees it after ForwardedHeaders.</summary>
    /// <returns>The IP.</returns>
    [HttpGet("ip")]
    public ActionResult<OkBody> ClientIp() => new OkBody(HttpContext.Connection.RemoteIpAddress?.ToString() ?? string.Empty);

    /// <summary>Limited by the auth policy (10/min per IP).</summary>
    /// <returns>204.</returns>
    [HttpGet("limited")]
    [EnableRateLimiting("auth")]
    public IActionResult Limited() => NoContent();

    /// <summary>Writes log events carrying sensitive values.</summary>
    /// <returns>204.</returns>
    [HttpGet("log")]
    public IActionResult LogSensitive()
    {
        LogLogin(logger, "user@example.com", "hunter2", "access-sandbox-123");
        var body = new SensitiveBody("Alice", "hunter2", new NestedSecret("secret-abc", "visible"));
        LogRequest(logger, body);

        return NoContent();
    }

    [LoggerMessage(EventId = 9001, Level = LogLevel.Information, Message = "Login {Email} {Password} {AccessToken}")]
    private static partial void LogLogin(ILogger logger, string email, string password, string accessToken);

    [LoggerMessage(EventId = 9002, Level = LogLevel.Information, Message = "Body {@Body}")]
    private static partial void LogRequest(ILogger logger, SensitiveBody body);
}

/// <summary>Response body.</summary>
/// <param name="Value">A value.</param>
public sealed record OkBody(string Value);

/// <summary>Validation sample.</summary>
public sealed class SampleRequest
{
    /// <summary>Required, at most 10 characters.</summary>
    [Required]
    [StringLength(10)]
    public string? Name { get; set; }

    /// <summary>Between 1 and 5.</summary>
    [Range(1, 5)]
    public int Count { get; set; }
}

/// <summary>A destructured object with a sensitive member.</summary>
/// <param name="Name">Visible.</param>
/// <param name="Password">Redacted.</param>
/// <param name="Nested">Nested object.</param>
public sealed record SensitiveBody(string Name, string Password, NestedSecret Nested);

/// <summary>A nested object with a sensitive member.</summary>
/// <param name="ClientSecret">Redacted.</param>
/// <param name="Label">Visible.</param>
public sealed record NestedSecret(string ClientSecret, string Label);
