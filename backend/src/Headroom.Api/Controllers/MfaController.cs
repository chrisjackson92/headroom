// SECURITY-CRITICAL: requires independent review
// CON-002 §2: two-factor enrollment. Thin: behaviour is in MfaService.
using Headroom.Api.Auth;
using Headroom.Api.Http;
using Headroom.Application.Features.Profile;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Headroom.Api.Controllers;

/// <summary>Two-factor routes.</summary>
[ApiController]
[Route("api/me/mfa")]
[Tags("Me")]
public sealed class MfaController(MfaService mfa) : ControllerBase
{
    /// <summary>MFA status.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The documented response.</returns>
    [HttpGet(Name = "meMfaStatus")]
    [ProducesResponseType<MfaStatusDto>(StatusCodes.Status200OK, "application/json")]
    [ProblemResponse(StatusCodes.Status401Unauthorized)]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> MfaStatus(CancellationToken cancellationToken)
    {
        return Ok(await mfa.GetStatusAsync(cancellationToken));
    }

    /// <summary>Returns the authenticator key to enroll.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The documented response.</returns>
    [HttpPost("setup", Name = "meMfaSetup")]
    [Authorize(Policy = AuthPolicies.NotDemo)]
    [ProducesResponseType<MfaSetupDto>(StatusCodes.Status200OK, "application/json")]
    [ProblemResponse(StatusCodes.Status401Unauthorized)]
    [ProblemResponse(StatusCodes.Status403Forbidden)]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> MfaSetup(CancellationToken cancellationToken)
    {
        return Ok(await mfa.SetupAsync(cancellationToken));
    }

    /// <summary>Enables MFA and returns recovery codes once.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <param name="request">Authenticator code.</param>
    /// <returns>The documented response.</returns>
    [HttpPost("enable", Name = "meMfaEnable")]
    [Authorize(Policy = AuthPolicies.NotDemo)]
    [ProducesResponseType<RecoveryCodesDto>(StatusCodes.Status200OK, "application/json")]
    [ProblemResponse(StatusCodes.Status401Unauthorized)]
    [ProblemResponse(StatusCodes.Status403Forbidden)]
    [ProblemResponse(StatusCodes.Status422UnprocessableEntity)]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> MfaEnable(MfaCodeRequest request, CancellationToken cancellationToken)
    {
        return Ok(await mfa.EnableAsync(request, cancellationToken));
    }

    /// <summary>Disables MFA.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <param name="request">Password and authenticator code.</param>
    /// <returns>The documented response.</returns>
    [HttpPost("disable", Name = "meMfaDisable")]
    [Authorize(Policy = AuthPolicies.NotDemo)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProblemResponse(StatusCodes.Status401Unauthorized)]
    [ProblemResponse(StatusCodes.Status403Forbidden)]
    [ProblemResponse(StatusCodes.Status409Conflict)]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> MfaDisable(MfaDisableRequest request, CancellationToken cancellationToken)
    {
        await mfa.DisableAsync(request, cancellationToken);
        return NoContent();
    }

    /// <summary>Replaces the recovery codes.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <param name="request">Authenticator code.</param>
    /// <returns>The documented response.</returns>
    [HttpPost("recovery-codes", Name = "meMfaRecoveryCodes")]
    [Authorize(Policy = AuthPolicies.NotDemo)]
    [ProducesResponseType<RecoveryCodesDto>(StatusCodes.Status200OK, "application/json")]
    [ProblemResponse(StatusCodes.Status401Unauthorized)]
    [ProblemResponse(StatusCodes.Status403Forbidden)]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> MfaRecoveryCodes(MfaCodeRequest request, CancellationToken cancellationToken)
    {
        return Ok(await mfa.RegenerateRecoveryCodesAsync(request, cancellationToken));
    }
}
