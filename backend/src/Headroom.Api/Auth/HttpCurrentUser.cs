// SECURITY-CRITICAL: requires independent review
// Feeds the per-user query filter from the authenticated principal only (BLU-003 §1.2 rule 4). Never read
// a user ID from route, query, header or body here.
using System.Security.Claims;
using Headroom.Application.Abstractions;
using Headroom.Application.Jobs;

namespace Headroom.Api.Auth;

/// <summary><see cref="ICurrentUser"/> backed by the authenticated <see cref="ClaimsPrincipal"/>.</summary>
internal sealed class HttpCurrentUser(IHttpContextAccessor accessor, JobUserContext background) : ICurrentUser
{
    /// <inheritdoc />
    public Guid? UserId
    {
        get
        {
            // Outside a request (the in-process sync worker) the user is the one the worker entered into its own
            // DI scope; inside a request the principal alone decides and the worker context is never consulted.
            if (accessor.HttpContext is null)
            {
                return background.UserId;
            }

            var principal = accessor.HttpContext.User;
            if (principal.Identity?.IsAuthenticated != true)
            {
                return null;
            }

            return Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
        }
    }
}
