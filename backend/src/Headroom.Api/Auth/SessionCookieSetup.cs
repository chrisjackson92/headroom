// SECURITY-CRITICAL: requires independent review
// The session and two-factor cookies of CON-001 §2.1 and §2.3. Never redirects: an API caller gets a 401 or 403
// problem. Reading guide: SessionValidator holds the lifetime and revocation rules, SessionManager issues cookies.
using Headroom.Application.Abstractions;
using Headroom.Infrastructure.Identity;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;

namespace Headroom.Api.Auth;

/// <summary>Identity and cookie authentication registration.</summary>
internal static class SessionCookieSetup
{
    /// <summary>Session cookie name (CON-001 §2.1).</summary>
    public const string CookieName = "__Host-hr_session";

    /// <summary>Second-factor cookie name (CON-001 §2.3).</summary>
    public const string MfaCookieName = "__Host-hr_2fa";

    /// <summary>Sliding idle timeout (CON-001 §2.1).</summary>
    public static readonly TimeSpan IdleTimeout = TimeSpan.FromMinutes(30);

    /// <summary>Window to supply the second factor (CON-001 §2.3).</summary>
    public static readonly TimeSpan MfaWindow = TimeSpan.FromMinutes(5);

    public static IServiceCollection AddHeadroomSession(this IServiceCollection services)
    {
        services.AddHeadroomIdentity()
            .AddSignInManager()
            .AddClaimsPrincipalFactory<HeadroomClaimsPrincipalFactory>();
        services.AddScoped<ISessionManager, SessionManager>();

        services.AddAuthentication(IdentityConstants.ApplicationScheme)
            .AddCookie(IdentityConstants.ApplicationScheme, ConfigureSession)
            .AddCookie(IdentityConstants.TwoFactorUserIdScheme, o =>
            {
                Harden(o, MfaCookieName);
                o.ExpireTimeSpan = MfaWindow;
                o.SlidingExpiration = false;
            });
        return services;
    }

    private static void ConfigureSession(CookieAuthenticationOptions options)
    {
        Harden(options, CookieName);
        options.ExpireTimeSpan = IdleTimeout;
        options.SlidingExpiration = true;
        options.Events.OnValidatePrincipal = SessionValidator.ValidateAsync;

        // The framework renews only after half the window, which would cut the idle timeout to as little as 15
        // minutes; renew on every request so "30 minutes idle" means 30.
        options.Events.OnCheckSlidingExpiration = context =>
        {
            context.ShouldRenew = true;
            return Task.CompletedTask;
        };
    }

    private static void Harden(CookieAuthenticationOptions options, string name)
    {
        options.Cookie.Name = name;
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.Path = "/";
        options.Events = new CookieAuthenticationEvents
        {
            OnRedirectToLogin = c => Status(c.Response, StatusCodes.Status401Unauthorized),
            OnRedirectToAccessDenied = c => Status(c.Response, StatusCodes.Status403Forbidden),
        };
    }

    private static Task Status(HttpResponse response, int status)
    {
        response.StatusCode = status;
        return Task.CompletedTask;
    }
}
