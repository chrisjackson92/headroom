// OpenAPI document (BLU-003 §1.1, GOV-008 §6). Served at /openapi/v1.json and written to backend/openapi.json
// at build time; CI fails when the committed file drifts. Conventions applied here so the generated
// TypeScript types are exact (CON-001 §8): camelCase, enums as strings, every property present (required),
// and RFC 9457 problem schemas with the code/traceId extensions. The health routes are added by hand because
// MapHealthChecks endpoints carry no API metadata and are otherwise absent from the document.
using Headroom.Api.Http;
using Headroom.Application.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Headroom.Api.Hosting;

/// <summary>OpenAPI registration and transformers.</summary>
internal static class OpenApiSetup
{
    public const string DocumentName = "v1";

    private const string JsonMediaType = "application/json";
    private const string ProblemSchemaName = "HeadroomProblem";
    private const string ValidationProblemSchemaName = "HeadroomValidationProblem";

    public static IServiceCollection AddHeadroomOpenApi(this IServiceCollection services)
    {
        services.AddOpenApi(DocumentName, o =>
        {
            o.AddDocumentTransformer(TransformDocument);
            o.AddOperationTransformer(NormalizeContent);
            o.AddSchemaTransformer(MarkRequiredProperties);
        });
        return services;
    }

    private static Task TransformDocument(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
    {
        document.Info = new OpenApiInfo { Title = "Headroom API", Version = DocumentName };

        // Same origin (CON-001 §1): no server URLs, which also keeps the build-time and runtime documents identical.
        document.Servers = [];
        document.Components ??= new OpenApiComponents();
        document.Components.Schemas ??= new Dictionary<string, IOpenApiSchema>(StringComparer.Ordinal);
        document.Components.Schemas[ProblemSchemaName] = ProblemSchema(withErrors: false);
        document.Components.Schemas[ValidationProblemSchemaName] = ProblemSchema(withErrors: true);
        // Error responses reference the Headroom problem schemas; the framework schema is left unused.
        document.Components.Schemas.Remove(nameof(ProblemDetails));
        AddHealthPaths(document);
        return Task.CompletedTask;
    }

    // REF: CON-002 §14 — keep in step with the MapHealthChecks routes in ApiHost.
    private static void AddHealthPaths(OpenApiDocument document)
    {
        document.Paths ??= [];
        document.Paths["/health/live"] = HealthPath("getHealthLive", "Process is up (CON-002 §14).", new OpenApiResponses
        {
            ["200"] = PlainTextResponse("Healthy"),
        });
        document.Paths["/health/ready"] = HealthPath("getHealthReady", "Database reachable (CON-002 §14).", new OpenApiResponses
        {
            ["200"] = PlainTextResponse("Healthy"),
            ["503"] = PlainTextResponse("Unhealthy"),
        });
    }

    private static OpenApiPathItem HealthPath(string operationId, string summary, OpenApiResponses responses) => new()
    {
        Operations = new Dictionary<HttpMethod, OpenApiOperation>
        {
            [HttpMethod.Get] = new OpenApiOperation { OperationId = operationId, Summary = summary, Responses = responses },
        },
    };

    private static OpenApiResponse PlainTextResponse(string description) => new()
    {
        Description = description,
        Content = new Dictionary<string, OpenApiMediaType>(StringComparer.Ordinal)
        {
            ["text/plain"] = new OpenApiMediaType { Schema = new OpenApiSchema { Type = JsonSchemaType.String } },
        },
    };

    // JSON only (CON-001 §7); every error response is a Headroom problem (CON-001 §3).
    private static Task NormalizeContent(OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
    {
        if (operation.RequestBody?.Content is { } body)
        {
            foreach (var mediaType in body.Keys.Where(k => k != JsonMediaType).ToList())
            {
                body.Remove(mediaType);
            }
        }

        foreach (var (status, response) in operation.Responses ?? [])
        {
            if (status[0] is '4' or '5' && response.Content?.TryGetValue(ProblemResponseAttribute.ProblemJson, out var content) == true)
            {
                var schema = status == "422" ? ValidationProblemSchemaName : ProblemSchemaName;
                content.Schema = new OpenApiSchemaReference(schema, context.Document);
            }
        }

        return Task.CompletedTask;
    }

    // CON-001 §8: nullable fields are always present with null, so every property is "required" in the schema,
    // except request fields the contract lets the client omit ([OptionalField]).
    private static Task MarkRequiredProperties(OpenApiSchema schema, OpenApiSchemaTransformerContext context, CancellationToken cancellationToken)
    {
        // The custom instant converter hides the type from the schema exporter.
        var type = context.JsonTypeInfo.Type;
        if (type == typeof(DateTimeOffset) || type == typeof(DateTimeOffset?))
        {
            schema.Type = type == typeof(DateTimeOffset) ? JsonSchemaType.String : JsonSchemaType.String | JsonSchemaType.Null;
            schema.Format = "date-time";
        }

        if (schema.Properties is not { Count: > 0 } properties)
        {
            return Task.CompletedTask;
        }

        var optional = context.JsonTypeInfo.Properties
            .Where(p => p.AttributeProvider?.IsDefined(typeof(OptionalFieldAttribute), inherit: false) == true)
            .Select(p => p.Name)
            .ToHashSet(StringComparer.Ordinal);
        schema.Required ??= new HashSet<string>(StringComparer.Ordinal);
        foreach (var (name, property) in properties)
        {
            if (!optional.Contains(name))
            {
                schema.Required.Add(name);
                continue;
            }

            // An optional field is omitted rather than sent as null.
            schema.Required.Remove(name);
            if (property is OpenApiSchema { Type: { } declared } value)
            {
                value.Type = declared & ~JsonSchemaType.Null;
            }
        }

        return Task.CompletedTask;
    }

    private static OpenApiSchema ProblemSchema(bool withErrors)
    {
        var schema = new OpenApiSchema
        {
            Type = JsonSchemaType.Object,
            Description = withErrors ? "RFC 9457 validation problem (CON-001 §3.1)." : "RFC 9457 problem (CON-001 §3).",
            Properties = new Dictionary<string, IOpenApiSchema>(StringComparer.Ordinal)
            {
                ["type"] = new OpenApiSchema { Type = JsonSchemaType.String },
                ["title"] = new OpenApiSchema { Type = JsonSchemaType.String },
                ["status"] = new OpenApiSchema { Type = JsonSchemaType.Integer, Format = "int32" },
                ["detail"] = new OpenApiSchema { Type = JsonSchemaType.String | JsonSchemaType.Null },
                ["instance"] = new OpenApiSchema { Type = JsonSchemaType.String | JsonSchemaType.Null },
                ["code"] = new OpenApiSchema { Type = JsonSchemaType.String },
                ["traceId"] = new OpenApiSchema { Type = JsonSchemaType.String },
            },
            Required = new HashSet<string>(StringComparer.Ordinal) { "type", "title", "status", "code", "traceId" },
        };

        if (withErrors)
        {
            schema.Properties["errors"] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                AdditionalProperties = new OpenApiSchema
                {
                    Type = JsonSchemaType.Array,
                    Items = new OpenApiSchema { Type = JsonSchemaType.String },
                },
            };
            schema.Required.Add("errors");
        }

        return schema;
    }
}
