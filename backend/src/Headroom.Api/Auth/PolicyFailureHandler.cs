// SECURITY-CRITICAL: requires independent review
// Gives a 403 the CON-002 code that explains it. It only ever turns a refusal into a more specific refusal.
using Headroom.Application.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;

namespace Headroom.Api.Auth;

/// <summary>Maps policy failures to error codes.</summary>
internal sealed class PolicyFailureHandler : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _default = new();

    /// <inheritdoc />
    public Task HandleAsync(
        RequestDelegate next, HttpContext context, AuthorizationPolicy policy, PolicyAuthorizationResult authorizeResult)
    {
        if (authorizeResult.Forbidden)
        {
            var policies = context.GetEndpoint()?.Metadata.GetOrderedMetadata<IAuthorizeData>()
                .Select(a => a.Policy).ToList() ?? [];
            if (policies.Contains(AuthPolicies.NotDemo) && context.User.HasClaim(AuthPolicies.DemoClaim, bool.TrueString))
            {
                throw new ForbiddenException("This is not available in the demo.", ErrorCodes.DemoRestricted);
            }

            if (policies.Contains(AuthPolicies.RealLinking))
            {
                throw context.User.HasClaim(AuthPolicies.MfaClaim, bool.TrueString)
                    ? new ForbiddenException("Real account linking is not enabled for you.", ErrorCodes.RealLinkingDisabled)
                    : new ForbiddenException("Turn on two-factor authentication first.", ErrorCodes.MfaRequiredForAction);
            }
        }

        return _default.HandleAsync(next, context, policy, authorizeResult);
    }
}
