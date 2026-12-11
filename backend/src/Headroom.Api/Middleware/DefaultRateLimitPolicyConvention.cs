// CON-001 §6: every controller action is rate limited. Actions that declare [EnableRateLimiting] or
// [DisableRateLimiting] (on the action or its controller) keep their own policy; all others get "standard".
// MapControllers().RequireRateLimiting(...) is not used because its metadata overrides the attributes.
using Microsoft.AspNetCore.Mvc.ApplicationModels;
using Microsoft.AspNetCore.RateLimiting;

namespace Headroom.Api.Middleware;

/// <summary>Applies <see cref="RateLimitPolicies.Standard"/> to actions without an explicit policy.</summary>
internal sealed class DefaultRateLimitPolicyConvention : IApplicationModelConvention
{
    /// <inheritdoc />
    public void Apply(ApplicationModel application)
    {
        foreach (var controller in application.Controllers)
        {
            foreach (var action in controller.Actions.Where(a => !HasExplicitPolicy(controller.Attributes) && !HasExplicitPolicy(a.Attributes)))
            {
                foreach (var selector in action.Selectors)
                {
                    selector.EndpointMetadata.Add(new EnableRateLimitingAttribute(RateLimitPolicies.Standard));
                }
            }
        }
    }

    private static bool HasExplicitPolicy(IEnumerable<object> attributes) =>
        attributes.Any(a => a is EnableRateLimitingAttribute or DisableRateLimitingAttribute);
}
