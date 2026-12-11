// SECURITY-CRITICAL: requires independent review
// The claims the authorization policies read. Rebuilt at sign-in and at every security-stamp check.
using System.Security.Claims;
using Headroom.Infrastructure.Persistence.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Headroom.Api.Auth;

/// <summary>Adds the demo, MFA and real-linking claims.</summary>
internal sealed class HeadroomClaimsPrincipalFactory(
    UserManager<User> users,
    RoleManager<Role> roles,
    IOptions<IdentityOptions> options)
    : UserClaimsPrincipalFactory<User, Role>(users, roles, options)
{
    /// <inheritdoc />
    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(User user)
    {
        var identity = await base.GenerateClaimsAsync(user);
        if (user.IsDemo)
        {
            identity.AddClaim(new Claim(AuthPolicies.DemoClaim, bool.TrueString));
        }

        if (user.TwoFactorEnabled)
        {
            identity.AddClaim(new Claim(AuthPolicies.MfaClaim, bool.TrueString));
        }

        if (user is { TwoFactorEnabled: true, RealLinkingEnabled: true, EmailConfirmed: true, IsDemo: false })
        {
            identity.AddClaim(new Claim(AuthPolicies.RealLinkingClaim, bool.TrueString));
        }

        return identity;
    }
}
