// Global exception handler (GOV-004 §4, CON-001 §3). The single place exceptions become HTTP responses;
// controllers never catch. Unhandled exceptions become a generic 500 with no exception text or stack trace;
// the full exception goes to the log with the same traceId the client sees.
using Headroom.Application.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Headroom.Api.Errors;

/// <summary>Maps exceptions to RFC 9457 responses.</summary>
internal sealed partial class HeadroomExceptionHandler(
    IProblemDetailsService problems,
    ILogger<HeadroomExceptionHandler> logger) : IExceptionHandler
{
    /// <inheritdoc />
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var problem = exception switch
        {
            DomainValidationException v => new HttpValidationProblemDetails(v.Errors.ToDictionary()) { Detail = v.Message },
            HeadroomException h => new ProblemDetails { Detail = h.Message },
            BadHttpRequestException => new ProblemDetails { Detail = "The request was malformed." },
            _ => new ProblemDetails { Detail = "An unexpected error occurred." },
        };

        var code = exception switch
        {
            HeadroomException h => h.Code,
            BadHttpRequestException => ErrorCodes.BadRequest,
            _ => ErrorCodes.InternalError,
        };

        var status = exception is BadHttpRequestException bad ? bad.StatusCode : ProblemCatalog.StatusFor(code);
        if (status >= StatusCodes.Status500InternalServerError)
        {
            LogUnhandled(logger, exception, httpContext.Request.Method, httpContext.Request.Path);
        }
        else
        {
            LogHandled(logger, code, status);
        }

        problem.Status = status;
        problem.Extensions[ProblemDetailsSetup.CodeKey] = code;
        httpContext.Response.StatusCode = status;
        return await problems.TryWriteAsync(new ProblemDetailsContext { HttpContext = httpContext, ProblemDetails = problem });
    }

    [LoggerMessage(EventId = 1001, Level = LogLevel.Error, Message = "Unhandled exception for {Method} {Path}")]
    private static partial void LogUnhandled(ILogger logger, Exception exception, string method, PathString path);

    [LoggerMessage(EventId = 1002, Level = LogLevel.Information, Message = "Request failed with {ErrorCode} ({StatusCode})")]
    private static partial void LogHandled(ILogger logger, string errorCode, int statusCode);
}
