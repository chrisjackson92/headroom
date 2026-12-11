// SECURITY-CRITICAL: requires independent review
// Profile and security routes (CON-002 §2). Contract stubs: every action answers 501 until its task lands
// (EVO-002 item 3). `DELETE /api/me` is not part of this sprint.
using Headroom.Api.Auth;
using Headroom.Api.Http;
using Headroom.Application.Common;
using Headroom.Application.Features.Auth;
using Headroom.Application.Features.Profile;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Headroom.Api.Controllers;

/// <summary>Profile and security routes.</summary>
[ApiController]
[Route("api/me")]
public sealed class MeController : ControllerBase
{
    /// <summary>Updates display name and time zone.</summary>
    /// <param name="request">Fields to change.</param>
    /// <returns>501 until implemented.</returns>
    [HttpPatch(Name = "meUpdate")]
    [ProducesResponseType<MeDto>(StatusCodes.Status200OK, "application/json")]
    [ProblemResponse(StatusCodes.Status401Unauthorized)]
    [ProblemResponse(StatusCodes.Status422UnprocessableEntity)]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public IActionResult Update(UpdateMeRequest request) => this.NotImplementedStub();

    /// <summary>Changes the password and revokes other sessions.</summary>
    /// <param name="request">Current and new password.</param>
    /// <returns>501 until implemented.</returns>
    [HttpPost("change-password", Name = "meChangePassword")]
    [Authorize(Policy = AuthPolicies.NotDemo)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProblemResponse(StatusCodes.Status401Unauthorized)]
    [ProblemResponse(StatusCodes.Status403Forbidden)]
    [ProblemResponse(StatusCodes.Status422UnprocessableEntity)]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public IActionResult ChangePassword(ChangePasswordRequest request) => this.NotImplementedStub();

    /// <summary>MFA status.</summary>
    /// <returns>501 until implemented.</returns>
    [HttpGet("mfa", Name = "meMfaStatus")]
    [ProducesResponseType<MfaStatusDto>(StatusCodes.Status200OK, "application/json")]
    [ProblemResponse(StatusCodes.Status401Unauthorized)]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public IActionResult MfaStatus() => this.NotImplementedStub();

    /// <summary>Returns the authenticator key to enroll.</summary>
    /// <returns>501 until implemented.</returns>
    [HttpPost("mfa/setup", Name = "meMfaSetup")]
    [Authorize(Policy = AuthPolicies.NotDemo)]
    [ProducesResponseType<MfaSetupDto>(StatusCodes.Status200OK, "application/json")]
    [ProblemResponse(StatusCodes.Status401Unauthorized)]
    [ProblemResponse(StatusCodes.Status403Forbidden)]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public IActionResult MfaSetup() => this.NotImplementedStub();

    /// <summary>Enables MFA and returns recovery codes once.</summary>
    /// <param name="request">Authenticator code.</param>
    /// <returns>501 until implemented.</returns>
    [HttpPost("mfa/enable", Name = "meMfaEnable")]
    [Authorize(Policy = AuthPolicies.NotDemo)]
    [ProducesResponseType<RecoveryCodesDto>(StatusCodes.Status200OK, "application/json")]
    [ProblemResponse(StatusCodes.Status401Unauthorized)]
    [ProblemResponse(StatusCodes.Status403Forbidden)]
    [ProblemResponse(StatusCodes.Status422UnprocessableEntity)]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public IActionResult MfaEnable(MfaCodeRequest request) => this.NotImplementedStub();

    /// <summary>Disables MFA.</summary>
    /// <param name="request">Password and authenticator code.</param>
    /// <returns>501 until implemented.</returns>
    [HttpPost("mfa/disable", Name = "meMfaDisable")]
    [Authorize(Policy = AuthPolicies.NotDemo)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProblemResponse(StatusCodes.Status401Unauthorized)]
    [ProblemResponse(StatusCodes.Status403Forbidden)]
    [ProblemResponse(StatusCodes.Status409Conflict)]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public IActionResult MfaDisable(MfaDisableRequest request) => this.NotImplementedStub();

    /// <summary>Replaces the recovery codes.</summary>
    /// <param name="request">Authenticator code.</param>
    /// <returns>501 until implemented.</returns>
    [HttpPost("mfa/recovery-codes", Name = "meMfaRecoveryCodes")]
    [Authorize(Policy = AuthPolicies.NotDemo)]
    [ProducesResponseType<RecoveryCodesDto>(StatusCodes.Status200OK, "application/json")]
    [ProblemResponse(StatusCodes.Status401Unauthorized)]
    [ProblemResponse(StatusCodes.Status403Forbidden)]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public IActionResult MfaRecoveryCodes(MfaCodeRequest request) => this.NotImplementedStub();

    /// <summary>Signs out everywhere, including here.</summary>
    /// <returns>501 until implemented.</returns>
    [HttpPost("sessions/revoke-all", Name = "meRevokeAllSessions")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProblemResponse(StatusCodes.Status401Unauthorized)]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public IActionResult RevokeAllSessions() => this.NotImplementedStub();

    /// <summary>The user's own sign-in and security history.</summary>
    /// <param name="limit">Page size, 1–200, default 50.</param>
    /// <param name="cursor">Cursor from the previous page.</param>
    /// <returns>501 until implemented.</returns>
    [HttpGet("security-events", Name = "meSecurityEvents")]
    [ProducesResponseType<Page<SecurityEventDto>>(StatusCodes.Status200OK, "application/json")]
    [ProblemResponse(StatusCodes.Status401Unauthorized)]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public IActionResult SecurityEvents([FromQuery] int? limit, [FromQuery] string? cursor) => this.NotImplementedStub();
}
