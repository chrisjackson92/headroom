// CON-001 §3.2 status/code table, plus the CON-002 additions. The only place an error code becomes an HTTP
// status. Consumers: HeadroomExceptionHandler, ProblemDetailsSetup, rate limiter rejection, API 404 fallback.
using System.Collections.Frozen;
using System.Diagnostics;
using Headroom.Application.Exceptions;
using Microsoft.AspNetCore.Http.Features;

namespace Headroom.Api.Errors;

/// <summary>Error code metadata for RFC 9457 responses.</summary>
internal static class ProblemCatalog
{
    /// <summary>Base of the problem <c>type</c> URI (CON-001 §3).</summary>
    public const string TypeBase = "https://headroom.app/errors/";

    private static readonly FrozenDictionary<string, (int Status, string Title)> Codes =
        new Dictionary<string, (int Status, string Title)>
        {
            [ErrorCodes.BadRequest] = (StatusCodes.Status400BadRequest, "Bad request"),
            [ErrorCodes.InvalidToken] = (StatusCodes.Status400BadRequest, "Invalid token"),
            [ErrorCodes.Unauthenticated] = (StatusCodes.Status401Unauthorized, "Not signed in"),
            [ErrorCodes.InvalidCredentials] = (StatusCodes.Status401Unauthorized, "Invalid credentials"),
            [ErrorCodes.Forbidden] = (StatusCodes.Status403Forbidden, "Forbidden"),
            [ErrorCodes.MfaRequiredForAction] = (StatusCodes.Status403Forbidden, "MFA required"),
            [ErrorCodes.RealLinkingDisabled] = (StatusCodes.Status403Forbidden, "Real linking disabled"),
            [ErrorCodes.EmailUnconfirmed] = (StatusCodes.Status403Forbidden, "Email not confirmed"),
            [ErrorCodes.DemoRestricted] = (StatusCodes.Status403Forbidden, "Not available in the demo"),
            [ErrorCodes.NotFound] = (StatusCodes.Status404NotFound, "Resource not found"),
            [ErrorCodes.Conflict] = (StatusCodes.Status409Conflict, "Conflict"),
            [ErrorCodes.DuplicateConnection] = (StatusCodes.Status409Conflict, "Institution already linked"),
            [ErrorCodes.CategoryInUse] = (StatusCodes.Status409Conflict, "Category in use"),
            [ErrorCodes.MonthClosed] = (StatusCodes.Status409Conflict, "Month closed"),
            [ErrorCodes.ConnectionReauthRequired] = (StatusCodes.Status409Conflict, "Reconnect required"),
            [ErrorCodes.ValidationFailed] = (StatusCodes.Status422UnprocessableEntity, "Validation failed"),
            [ErrorCodes.RateLimited] = (StatusCodes.Status429TooManyRequests, "Too many requests"),
            [ErrorCodes.InternalError] = (StatusCodes.Status500InternalServerError, "Internal server error"),
            [ErrorCodes.ProviderUnavailable] = (StatusCodes.Status502BadGateway, "Provider unavailable"),
        }.ToFrozenDictionary(StringComparer.Ordinal);

    /// <summary>HTTP status for <paramref name="code"/>; unknown codes are server errors.</summary>
    public static int StatusFor(string code) =>
        Codes.TryGetValue(code, out var entry) ? entry.Status : StatusCodes.Status500InternalServerError;

    /// <summary>Title for <paramref name="code"/>.</summary>
    public static string TitleFor(string code) =>
        Codes.TryGetValue(code, out var entry) ? entry.Title : "Error";

    /// <summary>Problem <c>type</c> URI. CON-001 §3.1 uses <c>validation</c> for 422.</summary>
    public static string TypeFor(string code) =>
        TypeBase + (code == ErrorCodes.ValidationFailed ? "validation" : code);

    /// <summary>Code used for framework-generated responses that only carry a status.</summary>
    public static string DefaultCodeFor(int status) => status switch
    {
        StatusCodes.Status401Unauthorized => ErrorCodes.Unauthenticated,
        StatusCodes.Status403Forbidden => ErrorCodes.Forbidden,
        StatusCodes.Status404NotFound => ErrorCodes.NotFound,
        StatusCodes.Status409Conflict => ErrorCodes.Conflict,
        StatusCodes.Status422UnprocessableEntity => ErrorCodes.ValidationFailed,
        StatusCodes.Status429TooManyRequests => ErrorCodes.RateLimited,
        StatusCodes.Status502BadGateway => ErrorCodes.ProviderUnavailable,
        >= StatusCodes.Status500InternalServerError => ErrorCodes.InternalError,
        _ => ErrorCodes.BadRequest,
    };

    /// <summary>
    /// The request's W3C trace identifier (CON-001 §3 example format). Uses the request activity, not
    /// <see cref="Activity.Current"/>, so problem responses and every log line of the request carry the
    /// same value even inside child spans.
    /// </summary>
    public static string TraceIdFor(HttpContext context) =>
        context.Features.Get<IHttpActivityFeature>()?.Activity?.Id
        ?? Activity.Current?.Id
        ?? context.TraceIdentifier;
}
