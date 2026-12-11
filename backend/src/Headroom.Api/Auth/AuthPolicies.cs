// SECURITY-CRITICAL: requires independent review
// Named authorization policies (CON-002 "Auth column", BLU-003 §7). The fallback policy (CON-002 "user") requires
// an authenticated user, so an endpoint is private unless it says [AllowAnonymous].
using Microsoft.AspNetCore.Authorization;

namespace Headroom.Api.Auth;

/// <summary>Policy names and registration.</summary>
internal static class AuthPolicies
{
    /// <summary>Signed in and not the demo user.</summary>
    public const string NotDemo = "notDemo";

    /// <summary>MFA enrolled, email confirmed and allowlisted.</summary>
    public const string RealLinking = "realLinking";

    /// <summary>The <c>admin</c> role.</summary>
    public const string Admin = "admin";

    /// <summary>Claim present with value <c>True</c> on the demo user's session.</summary>
    public const string DemoClaim = "hr:demo";

    /// <summary>Claim present with value <c>True</c> when the user has two-factor sign-in on.</summary>
    public const string MfaClaim = "hr:mfa";

    /// <summary>Claim present with value <c>True</c> when the user may link production providers.</summary>
    public const string RealLinkingClaim = "hr:real_linking";

    public static IServiceCollection AddHeadroomAuthorization(this IServiceCollection services)
    {
        var authenticated = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(authenticated)
            .SetDefaultPolicy(authenticated)
            .AddPolicy(NotDemo, p => p.RequireAuthenticatedUser()
                .RequireAssertion(c => !c.User.HasClaim(DemoClaim, bool.TrueString)))
            .AddPolicy(RealLinking, p => p.RequireAuthenticatedUser().RequireClaim(RealLinkingClaim, bool.TrueString))
            .AddPolicy(Admin, p => p.RequireAuthenticatedUser().RequireRole("admin"));
        services.AddSingleton<IAuthorizationMiddlewareResultHandler, PolicyFailureHandler>();
        return services;
    }
}
