// CON-001 §5 security headers on every response, including errors: the headers are applied in OnStarting,
// which still fires after the exception handler clears and rewrites the response.
namespace Headroom.Api.Middleware;

/// <summary>Adds the CON-001 §5 headers.</summary>
internal sealed class SecurityHeadersMiddleware(RequestDelegate next, IHostEnvironment environment)
{
    /// <summary>CON-001 §5 CSP; connect-src names the Plaid API hosts instead of a wildcard (A-028, EVO pending).</summary>
    public const string ContentSecurityPolicy =
        "default-src 'self'; script-src 'self' https://cdn.plaid.com; frame-src https://cdn.plaid.com; "
        + "connect-src 'self' https://production.plaid.com https://sandbox.plaid.com; img-src 'self' data:; style-src 'self' 'unsafe-inline'; "
        + "frame-ancestors 'none'; base-uri 'self'; form-action 'self'";

    // Development only: the Scalar UI (BLU-003 §1.1) needs an inline bootstrap script.
    private const string ScalarDevContentSecurityPolicy =
        "default-src 'self'; script-src 'self' 'unsafe-inline'; style-src 'self' 'unsafe-inline'; "
        + "img-src 'self' data:; font-src 'self' data:; connect-src 'self'; frame-ancestors 'none'";

    private const string Hsts = "max-age=31536000; includeSubDomains";

    /// <summary>Runs the middleware.</summary>
    /// <param name="context">HTTP context.</param>
    /// <returns>A task.</returns>
    public Task InvokeAsync(HttpContext context)
    {
        context.Response.OnStarting(() =>
        {
            Apply(context);
            return Task.CompletedTask;
        });
        return next(context);
    }

    private void Apply(HttpContext context)
    {
        var headers = context.Response.Headers;
        var path = context.Request.Path;
        headers.ContentSecurityPolicy = environment.IsDevelopment() && path.StartsWithSegments("/scalar")
            ? ScalarDevContentSecurityPolicy
            : ContentSecurityPolicy;
        headers.XContentTypeOptions = "nosniff";
        headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
        headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
        if (environment.IsProduction())
        {
            headers.StrictTransportSecurity = Hsts;
        }

        if (path.StartsWithSegments("/api"))
        {
            headers.CacheControl = "no-store";
        }
    }
}
