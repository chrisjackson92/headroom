// SECURITY-CRITICAL: requires independent review
// CON-002 §2: the user's own security history.
using Headroom.Api.Http;
using Headroom.Application.Common;
using Headroom.Application.Features.Profile;
using Microsoft.AspNetCore.Mvc;

namespace Headroom.Api.Controllers;

/// <summary>Security history route.</summary>
[ApiController]
[Route("api/me")]
[Tags("Me")]
public sealed class SecurityEventsController(SecurityEventService events) : ControllerBase
{
    /// <summary>The user's own sign-in and security history.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <param name="limit">Page size, 1–200, default 50.</param>
    /// <param name="cursor">Cursor from the previous page.</param>
    /// <returns>The documented response.</returns>
    [HttpGet("security-events", Name = "meSecurityEvents")]
    [ProducesResponseType<Page<SecurityEventDto>>(StatusCodes.Status200OK, "application/json")]
    [ProblemResponse(StatusCodes.Status401Unauthorized)]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> SecurityEvents([FromQuery] int? limit, [FromQuery] string? cursor, CancellationToken cancellationToken)
    {
        return Ok(await events.ListAsync(limit, cursor, cancellationToken));
    }
}
