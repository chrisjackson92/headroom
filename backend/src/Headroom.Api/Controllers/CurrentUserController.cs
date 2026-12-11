// SECURITY-CRITICAL: requires independent review
// CON-002 §1: who is signed in.
using Headroom.Api.Http;
using Headroom.Application.Features.Auth;
using Headroom.Application.Features.Profile;
using Microsoft.AspNetCore.Mvc;

namespace Headroom.Api.Controllers;

/// <summary>Current user route.</summary>
[ApiController]
[Route("api/auth")]
[Tags("Auth")]
public sealed class CurrentUserController(ProfileService profile) : ControllerBase
{
    /// <summary>The signed-in user.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The documented response.</returns>
    [HttpGet("me", Name = "authMe")]
    [ProducesResponseType<MeDto>(StatusCodes.Status200OK, "application/json")]
    [ProblemResponse(StatusCodes.Status401Unauthorized)]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Me(CancellationToken cancellationToken)
    {
        return Ok(await profile.GetAsync(cancellationToken));
    }
}
