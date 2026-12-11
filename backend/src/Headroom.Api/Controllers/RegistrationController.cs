// SECURITY-CRITICAL: requires independent review
// CON-002 §1: registration and email confirmation. Thin: behaviour is in RegistrationService.
using Headroom.Api.Http;
using Headroom.Api.Middleware;
using Headroom.Application.Features.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Headroom.Api.Controllers;

/// <summary>Registration routes.</summary>
[ApiController]
[Route("api/auth")]
[Tags("Auth")]
public sealed class RegistrationController(RegistrationService registration) : ControllerBase
{
    /// <summary>Registers an account; the answer never reveals whether the email exists.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <param name="request">Registration.</param>
    /// <returns>The documented response.</returns>
    [HttpPost("register", Name = "authRegister")]
    [AllowAnonymous] // REF: CON-002 §1 (anon)
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    [ProducesResponseType<AcceptedDto>(StatusCodes.Status202Accepted, "application/json")]
    [ProblemResponse(StatusCodes.Status422UnprocessableEntity)]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        return Accepted(await registration.RegisterAsync(request, cancellationToken));
    }

    /// <summary>Confirms an email address.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <param name="request">User ID and token.</param>
    /// <returns>The documented response.</returns>
    [HttpPost("confirm-email", Name = "authConfirmEmail")]
    [AllowAnonymous] // REF: CON-002 §1 (anon)
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProblemResponse(StatusCodes.Status400BadRequest)]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> ConfirmEmail(ConfirmEmailRequest request, CancellationToken cancellationToken)
    {
        await registration.ConfirmEmailAsync(request, cancellationToken);
        return NoContent();
    }

    /// <summary>Sends the confirmation email again.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <param name="request">Email.</param>
    /// <returns>The documented response.</returns>
    [HttpPost("resend-confirmation", Name = "authResendConfirmation")]
    [AllowAnonymous] // REF: CON-002 §1 (anon)
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    [ProducesResponseType<AcceptedDto>(StatusCodes.Status202Accepted, "application/json")]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> ResendConfirmation(ResendConfirmationRequest request, CancellationToken cancellationToken)
    {
        return Accepted(await registration.ResendConfirmationAsync(request, cancellationToken));
    }
}
