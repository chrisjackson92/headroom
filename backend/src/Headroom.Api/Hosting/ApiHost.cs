// API composition root. Reading guide: ConfigureServices registers everything; ConfigurePipeline follows the
// BLU-003 §1.2 order: ForwardedHeaders → (log context, request log) → ExceptionHandler → SecurityHeaders →
// static files/routing → Authentication → RateLimiter → Authorization → Antiforgery → endpoints.
using System.Text.Json;
using System.Text.Json.Serialization;
using Headroom.Api.Auth;
using Headroom.Api.Errors;
using Headroom.Api.Http;
using Headroom.Api.Middleware;
using Headroom.Application;
using Headroom.Application.Abstractions;
using Headroom.Application.Exceptions;
using Headroom.Application.Jobs;
using Headroom.Infrastructure;
using Headroom.Infrastructure.Configuration;
using Headroom.Infrastructure.Email;
using Headroom.Infrastructure.Observability;
using Headroom.Infrastructure.Persistence;
using Headroom.Infrastructure.Providers;
using Headroom.Infrastructure.Providers.Plaid;
using Headroom.Infrastructure.Security;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Options;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using Scalar.AspNetCore;
using Serilog;
using Serilog.Context;
using Serilog.Events;

namespace Headroom.Api.Hosting;

/// <summary>Service registration and middleware pipeline for Headroom.Api.</summary>
internal static class ApiHost
{
    private const string DevCorsPolicy = "dev";
    private const string RouteTemplateProperty = "RouteTemplate";
    private const string RouteTemplateItem = "Headroom.RouteTemplateRecorded";
    private const string UnmatchedRoute = "(unmatched)";

    /// <summary>Environment name used while dotnet-getdocument writes openapi.json at build time.</summary>
    public const string DocumentGenerationEnvironment = "OpenApiGeneration";

    /// <summary>
    /// dotnet-getdocument (Microsoft.Extensions.ApiDescription.Server) starts the host to write openapi.json at
    /// build time, without secrets. It then runs in <see cref="DocumentGenerationEnvironment"/> and skips startup
    /// options validation; the endpoint and schema model are unchanged.
    /// </summary>
    public static bool IsBuildTimeDocumentGeneration =>
        System.Reflection.Assembly.GetEntryAssembly()?.GetName().Name == "GetDocument.Insider";

    public static void ConfigureServices(WebApplicationBuilder builder)
    {
        var services = builder.Services;
        var configuration = builder.Configuration;

        // Each host owns its logger; the static Log.Logger is never set (parallel test hosts, jobs host).
        services.AddSerilog((sp, logger) => HeadroomLogging.Configure(logger, configuration, sp), preserveStaticLogger: true);
        services.AddHeadroomTelemetry(
            configuration,
            "headroom-api",
            tracing: t => t.AddAspNetCoreInstrumentation(),
            metrics: m => m.AddAspNetCoreInstrumentation());

        services.AddAllOptions(configuration, validateOnStart: !IsBuildTimeDocumentGeneration);
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, HttpCurrentUser>();
        services.AddScoped<JobUserContext>(); // the sync worker's scope (see HttpCurrentUser)
        services.AddPersistence();
        services.AddDataProtection().PersistKeysToDbContext<AppDbContext>().SetApplicationName("headroom");

        services.AddControllers(o =>
            {
                o.Conventions.Add(new DefaultRateLimitPolicyConvention());
                o.Filters.Add<ValidationFilter>();
            })
            .AddJsonOptions(o => ConfigureJson(o.JsonSerializerOptions));
        services.ConfigureHttpJsonOptions(o => ConfigureJson(o.SerializerOptions));
        services.AddHeadroomProblemDetails();
        services.AddHeadroomRateLimiting();
        services.AddHeadroomOpenApi();
        services.AddHeadroomSession();
        services.AddHeadroomAuthorization();
        services.AddHeadroomAntiforgery();
        services.AddApplicationIdentity();
        services.AddAccountEmail();
        services.AddPwnedPasswordCheck();
        services.AddEnvelopeEncryption();
        services.AddPlaidProvider();
        services.AddSyncDispatcher(runWorker: !IsBuildTimeDocumentGeneration && configuration.GetValue("Sync:WorkerEnabled", true));
        services.AddApplicationConnections();
        services.AddScoped<IRequestMetadata, RequestMetadata>();
        services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database", tags: [DatabaseHealthCheck.ReadyTag]);
        services.AddOptions<ForwardedHeadersOptions>().Configure<IOptions<SecurityOptions>>(ConfigureForwardedHeaders);

        if (builder.Environment.IsDevelopment())
        {
            // CON-001 §4: Development-only policy for API tooling. No CORS policy exists in production.
            services.AddCors(o => o.AddPolicy(DevCorsPolicy, p => p
                .WithOrigins("http://localhost:5173").AllowCredentials()
                .WithHeaders("Content-Type", "X-XSRF-TOKEN").WithMethods("GET", "POST", "PUT", "PATCH", "DELETE")));
        }
    }

    public static void ConfigurePipeline(WebApplication app)
    {
        app.UseForwardedHeaders();
        app.Use(PushTraceIdAsync);
        app.UseSerilogRequestLogging(o => ConfigureRequestLogging(o, app.Services.GetRequiredService<Serilog.ILogger>()));
        app.UseExceptionHandler();
        app.UseMiddleware<SecurityHeadersMiddleware>();
        app.UseStatusCodePages();
        app.UseStaticFiles();
        app.UseRouting();
        app.Use(RecordRouteTemplateAsync);
        if (app.Environment.IsDevelopment())
        {
            app.UseCors(DevCorsPolicy);
        }

        // Authentication precedes the rate limiter because the "standard" and "sync" limits partition by user
        // (CON-001 §6); see the SPR-002-BE Blockers table (BLU-003 §1.2 lists the opposite order).
        app.UseAuthentication();
        app.UseMiddleware<StaleSessionMiddleware>();
        app.Use(PushUserIdAsync);
        app.UseRateLimiter();
        app.UseAuthorization();
        app.UseMiddleware<AntiforgeryMiddleware>();

        MapEndpoints(app);
    }

    private static void MapEndpoints(WebApplication app)
    {
        // Controllers get the "standard" rate limit unless they declare their own (DefaultRateLimitPolicyConvention).
        app.MapControllers();

        // REF: CON-002 §14 — health endpoints are anonymous.
        app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false }).AllowAnonymous();
        app.MapHealthChecks("/health/ready", new HealthCheckOptions
        {
            Predicate = check => check.Tags.Contains(DatabaseHealthCheck.ReadyTag),
        }).AllowAnonymous();

        // REF: BLU-003 §1.1 — the OpenAPI document is public; Scalar UI in Development only.
        app.MapOpenApi().AllowAnonymous();
        if (app.Environment.IsDevelopment())
        {
            app.MapScalarApiReference().AllowAnonymous();
        }

        // REF: CON-001 §1 — unknown /api and /health paths are Problem JSON 404, never the SPA shell.
        app.MapFallback("/api/{**path}", ApiNotFoundAsync).AllowAnonymous();
        app.MapFallback("/health/{**path}", ApiNotFoundAsync).AllowAnonymous();
        // REF: CON-001 §1, GOV-008 A-1 — client routes get the SPA shell.
        app.MapFallbackToFile("index.html").AllowAnonymous();
    }

    private static Task ApiNotFoundAsync(HttpContext context) =>
        throw new NotFoundException("No API route matches this path.");

    private static void ConfigureJson(JsonSerializerOptions json)
    {
        json.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        json.DefaultIgnoreCondition = JsonIgnoreCondition.Never;
        json.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false));
        json.Converters.Add(new UtcInstantJsonConverter());
        // CON-001 §8: numbers are JSON numbers, never strings.
        json.NumberHandling = JsonNumberHandling.Strict;
    }

    // SECURITY-CRITICAL: requires independent review
    // Only Security:TrustedProxyNetworks may set the client IP (CON-001 §2.6, BLU-002 §3.17). The framework
    // default trusts loopback; that default is cleared. ForwardedHeadersMiddleware trusts EVERY peer when both
    // KnownIPNetworks and KnownProxies are empty, so with no trusted networks forwarded headers are switched off.
    private static void ConfigureForwardedHeaders(ForwardedHeadersOptions options, IOptions<SecurityOptions> security)
    {
        options.KnownIPNetworks.Clear();
        options.KnownProxies.Clear();
        foreach (var cidr in security.Value.TrustedProxyNetworks)
        {
            options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(cidr));
        }

        options.ForwardedHeaders = options.KnownIPNetworks.Count == 0
            ? ForwardedHeaders.None
            : ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    }

    // Every log line of a request carries TraceId equal to the problem-details traceId (T-006).
    private static async Task PushTraceIdAsync(HttpContext context, RequestDelegate next)
    {
        using (LogContext.PushProperty("TraceId", ProblemCatalog.TraceIdFor(context)))
        {
            await next(context);
        }
    }

    // Application logs identify a user by GUID only (GOV-006).
    private static async Task PushUserIdAsync(HttpContext context, RequestDelegate next)
    {
        using (LogContext.PushProperty("UserId", context.RequestServices.GetRequiredService<ICurrentUser>().UserId))
        {
            await next(context);
        }
    }

    // Records the matched route template (never the raw path or query string) for the request log line.
    private static Task RecordRouteTemplateAsync(HttpContext context, RequestDelegate next)
    {
        if (context.GetEndpoint() is RouteEndpoint endpoint)
        {
            context.Items[RouteTemplateItem] = true;
            context.RequestServices.GetRequiredService<IDiagnosticContext>()
                .Set(RouteTemplateProperty, endpoint.RoutePattern.RawText ?? UnmatchedRoute);
        }

        return next(context);
    }

    // One line per request: method, route template (never the query string), status, elapsed, TraceId.
    private static void ConfigureRequestLogging(Serilog.AspNetCore.RequestLoggingOptions options, Serilog.ILogger logger)
    {
        options.Logger = logger;
        options.MessageTemplate = "HTTP {RequestMethod} {RouteTemplate} responded {StatusCode} in {Elapsed:0.0000} ms";
        options.EnrichDiagnosticContext = (diagnostics, http) =>
        {
            // The exception handler clears the endpoint, so the template recorded after routing is kept.
            if (!http.Items.ContainsKey(RouteTemplateItem))
            {
                diagnostics.Set(RouteTemplateProperty, UnmatchedRoute);
            }
        };
        options.GetLevel = (http, _, exception) =>
            exception is not null || http.Response.StatusCode >= StatusCodes.Status500InternalServerError
                ? LogEventLevel.Error
                : LogEventLevel.Information;
    }
}
