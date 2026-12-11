// SECURITY-CRITICAL: requires independent review
// Feeds the per-user query filter from the authenticated principal only (BLU-003 §1.2 rule 4). Never read
// a user ID from route, query, header or body here.
using System.Security.Claims;
using Headroom.Application.Abstractions;

namespace Headroom.Api.Auth;

/// <summary><see cref="ICurrentUser"/> backed by the authenticated <see cref="ClaimsPrincipal"/>.</summary>
internal sealed class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    /// <inheritdoc />
    public Guid? UserId
    {
        get
        {
            var principal = accessor.HttpContext?.User;
            if (principal?.Identity?.IsAuthenticated != true)
            {
                return null;
            }

            return Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
        }
    }
}
