// SECURITY-CRITICAL: requires independent review
// CSRF defense in depth (CON-001 §2.2). Reading guide:
//   XsrfCookie.Issue        → sets the HttpOnly antiforgery cookie plus the readable XSRF-TOKEN.
//   AntiforgeryMiddleware   → every unsafe /api request except /api/webhooks/* must carry X-XSRF-TOKEN.
//   StaleSessionMiddleware  → a 401 for an expired session cookie also clears it and issues an anonymous token,
//                             so the next sign-in is not rejected for carrying the old user's token.
// Failure mode: if the middleware is removed or reordered before authorization, state changes lose CSRF protection.
using Headroom.Application.Exceptions;
using Microsoft.AspNetCore.Antiforgery;

namespace Headroom.Api.Auth;

/// <summary>Antiforgery registration and names.</summary>
internal static class CsrfProtection
{
    public const string CookieName = "XSRF-TOKEN";
    public const string HeaderName = "X-XSRF-TOKEN";
    public const string StateCookieName = "__Host-hr_csrf";

    public static IServiceCollection AddHeadroomAntiforgery(this IServiceCollection services)
    {
        services.AddAntiforgery(o =>
        {
            o.HeaderName = HeaderName;
            o.SuppressXFrameOptionsHeader = true; // CSP frame-ancestors 'none' covers framing (CON-001 §5)
            o.Cookie = new AlwaysSecureCookieBuilder
            {
                Name = StateCookieName,
                HttpOnly = true,
                SameSite = SameSiteMode.Strict,
                Path = "/",
                IsEssential = true,
            };
        });
        services.AddSingleton<XsrfCookie>();
        return services;
    }

    // SecurePolicy.Always would make antiforgery throw on http://localhost, which CON-001 §2.1 requires to work
    // with the same flags, so the Secure attribute is set here instead.
    private sealed class AlwaysSecureCookieBuilder : CookieBuilder
    {
        public override CookieOptions Build(HttpContext context, DateTimeOffset expiresFrom)
        {
            var options = base.Build(context, expiresFrom);
            options.Secure = true;
            return options;
        }
    }
}

/// <summary>Issues the token pair for the request's current identity.</summary>
public sealed class XsrfCookie(IAntiforgery antiforgery)
{
    /// <summary>Stores the antiforgery cookie and writes the readable token.</summary>
    /// <param name="context">Request context.</param>
    public void Issue(HttpContext context)
    {
        var tokens = antiforgery.GetAndStoreTokens(context);
        // REASON: CON-001 §2.2 requires XSRF-TOKEN to be readable by JavaScript so the SPA can echo it in the
        // X-XSRF-TOKEN header. It holds no credential: the session cookie stays HttpOnly. REF: EVO-005
#pragma warning disable S3330
        context.Response.Cookies.Append(
            CsrfProtection.CookieName,
            tokens.RequestToken!,
            new CookieOptions { HttpOnly = false, Secure = true, SameSite = SameSiteMode.Strict, Path = "/", IsEssential = true });
#pragma warning restore S3330
    }
}

/// <summary>Validates the antiforgery token on unsafe API requests.</summary>
internal sealed class AntiforgeryMiddleware(RequestDelegate next, IAntiforgery antiforgery)
{
    public async Task InvokeAsync(HttpContext context)
    {
        if (RequiresToken(context.Request))
        {
            try
            {
                await antiforgery.ValidateRequestAsync(context);
            }
            catch (AntiforgeryValidationException)
            {
                throw new BadRequestException("The antiforgery token is missing or invalid.");
            }
        }

        await next(context);
    }

    private static bool RequiresToken(HttpRequest request) =>
        !(HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method)
            || HttpMethods.IsOptions(request.Method) || HttpMethods.IsTrace(request.Method))
        && request.Path.StartsWithSegments("/api")
        && !request.Path.StartsWithSegments("/api/webhooks"); // REF: CON-001 §2.2 — signature-verified instead
}

/// <summary>Clears a session cookie that no longer authenticates, when the answer is 401.</summary>
internal sealed class StaleSessionMiddleware(RequestDelegate next, XsrfCookie xsrf)
{
    public Task InvokeAsync(HttpContext context)
    {
        if (context.User.Identity?.IsAuthenticated != true
            && context.Request.Cookies.ContainsKey(SessionCookieSetup.CookieName))
        {
            context.Response.OnStarting(() =>
            {
                if (context.Response.StatusCode == StatusCodes.Status401Unauthorized
                    && context.User.Identity?.IsAuthenticated != true)
                {
                    context.Response.Cookies.Delete(
                        SessionCookieSetup.CookieName,
                        new CookieOptions { HttpOnly = true, Secure = true, SameSite = SameSiteMode.Strict, Path = "/" });
                    xsrf.Issue(context);
                }

                return Task.CompletedTask;
            });
        }

        return next(context);
    }
}
