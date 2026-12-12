// SECURITY-CRITICAL: requires independent review
// CON-002 §2: profile and sessions. `DELETE /api/me` is not part of this sprint.
using Headroom.Api.Auth;
using Headroom.Api.Http;
using Headroom.Application.Features.Auth;
using Headroom.Application.Features.Profile;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Headroom.Api.Controllers;

/// <summary>Profile and session routes.</summary>
[ApiController]
[Route("api/me")]
[Tags("Me")]
public sealed class MeController(ProfileService profile) : ControllerBase
{
    /// <summary>Updates display name and time zone.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <param name="request">Fields to change.</param>
    /// <returns>The documented response.</returns>
    [HttpPatch(Name = "meUpdate")]
    [ProducesResponseType<MeDto>(StatusCodes.Status200OK, "application/json")]
    [ProblemResponse(StatusCodes.Status401Unauthorized)]
    [ProblemResponse(StatusCodes.Status422UnprocessableEntity)]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Update(UpdateMeRequest request, CancellationToken cancellationToken)
    {
        return Ok(await profile.UpdateAsync(request, cancellationToken));
    }

    /// <summary>Changes the password and revokes other sessions.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <param name="request">Current and new password.</param>
    /// <returns>The documented response.</returns>
    [HttpPost("change-password", Name = "meChangePassword")]
    [Authorize(Policy = AuthPolicies.NotDemo)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProblemResponse(StatusCodes.Status401Unauthorized)]
    [ProblemResponse(StatusCodes.Status403Forbidden)]
    [ProblemResponse(StatusCodes.Status422UnprocessableEntity)]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        await profile.ChangePasswordAsync(request, cancellationToken);
        return NoContent();
    }

    /// <summary>Signs out everywhere, including here.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The documented response.</returns>
    [HttpPost("sessions/revoke-all", Name = "meRevokeAllSessions")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProblemResponse(StatusCodes.Status401Unauthorized)]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> RevokeAllSessions(CancellationToken cancellationToken)
    {
        await profile.RevokeAllSessionsAsync(cancellationToken);
        return NoContent();
    }

    /// <summary>Deletes the account and all its data after revoking provider connections.</summary>
    /// <param name="request">Password, and the authenticator code when MFA is enabled.</param>
    /// <returns>501 until implemented (SPR-003-BE T-042).</returns>
    [HttpDelete(Name = "meDelete")]
    [Authorize(Policy = AuthPolicies.NotDemo)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProblemResponse(StatusCodes.Status401Unauthorized)]
    [ProblemResponse(StatusCodes.Status403Forbidden)]
    [ProblemResponse(StatusCodes.Status422UnprocessableEntity)]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public IActionResult Delete(DeleteAccountRequest request) => this.NotImplementedStub();
}
