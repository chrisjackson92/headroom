using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;

namespace Headroom.Api.Errors;

/// <summary>
/// Makes every problem response CON-001 §3 shaped: stable <c>code</c>, <c>type</c> from the code, catalog
/// title, <c>instance</c> = path, and <c>traceId</c>. Applies to framework-generated problems too.
/// </summary>
internal static class ProblemDetailsSetup
{
    public const string CodeKey = "code";
    public const string TraceIdKey = "traceId";

    public static IServiceCollection AddHeadroomProblemDetails(this IServiceCollection services)
    {
        services.AddProblemDetails(o => o.CustomizeProblemDetails = Customize);
        services.AddExceptionHandler<HeadroomExceptionHandler>();
        services.Configure<MvcOptions>(o => o.ModelMetadataDetailsProviders.Add(new SystemTextJsonValidationMetadataProvider()));
        services.Configure<ApiBehaviorOptions>(o => o.InvalidModelStateResponseFactory = InvalidModelState);
        return services;
    }

    private static void Customize(ProblemDetailsContext context)
    {
        var problem = context.ProblemDetails;
        var http = context.HttpContext;
        var status = problem.Status ?? http.Response.StatusCode;
        var code = problem.Extensions.TryGetValue(CodeKey, out var existing) && existing is string s
            ? s
            : ProblemCatalog.DefaultCodeFor(status);

        problem.Status = status;
        problem.Type = ProblemCatalog.TypeFor(code);
        problem.Title = ProblemCatalog.TitleFor(code);
        problem.Instance ??= http.Request.Path;
        problem.Extensions[CodeKey] = code;
        problem.Extensions[TraceIdKey] = ProblemCatalog.TraceIdFor(http);
    }

    // [ApiController] model-state failures. Malformed JSON is 400 bad_request; field errors are
    // 422 validation_failed with camelCase JSON paths as keys (CON-001 §3.1).
    private static ObjectResult InvalidModelState(ActionContext context)
    {
        var factory = context.HttpContext.RequestServices.GetRequiredService<ProblemDetailsFactory>();
        var malformed = context.ModelState.Any(kv =>
            kv.Key.StartsWith('$') || kv.Value!.Errors.Any(e => e.Exception is JsonException));

        if (malformed)
        {
            var badRequest = factory.CreateProblemDetails(
                context.HttpContext, StatusCodes.Status400BadRequest, detail: "The request body is not valid JSON.");
            return Problem(badRequest);
        }

        var validation = factory.CreateValidationProblemDetails(
            context.HttpContext,
            context.ModelState,
            StatusCodes.Status422UnprocessableEntity,
            detail: "One or more fields failed validation.");
        return Problem(validation);
    }

    private static ObjectResult Problem(ProblemDetails problem) => new(problem)
    {
        StatusCode = problem.Status,
        ContentTypes = { "application/problem+json" },
    };
}
