// SECURITY-CRITICAL: requires independent review
// The session cookie of CON-001 §2.1. Never redirects: an API caller gets a 401 or 403 problem.
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;

namespace Headroom.Api.Auth;

/// <summary>Cookie authentication registration.</summary>
internal static class SessionCookieSetup
{
    /// <summary>Session cookie name (CON-001 §2.1).</summary>
    public const string CookieName = "__Host-hr_session";

    public static IServiceCollection AddHeadroomSessionCookie(this IServiceCollection services)
    {
        services.AddAuthentication(IdentityConstants.ApplicationScheme)
            .AddCookie(IdentityConstants.ApplicationScheme, o =>
            {
                o.Cookie.Name = CookieName;
                o.Cookie.HttpOnly = true;
                o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                o.Cookie.SameSite = SameSiteMode.Strict;
                o.Cookie.Path = "/";
                o.Events = new CookieAuthenticationEvents
                {
                    OnRedirectToLogin = c => Status(c.Response, StatusCodes.Status401Unauthorized),
                    OnRedirectToAccessDenied = c => Status(c.Response, StatusCodes.Status403Forbidden),
                };
            });
        return services;
    }

    private static Task Status(HttpResponse response, int status)
    {
        response.StatusCode = status;
        return Task.CompletedTask;
    }
}
