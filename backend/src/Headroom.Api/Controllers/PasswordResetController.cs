// SECURITY-CRITICAL: requires independent review
// CON-002 §1: forgotten-password flow. Thin: behaviour is in PasswordResetService.
using Headroom.Api.Http;
using Headroom.Api.Middleware;
using Headroom.Application.Features.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Headroom.Api.Controllers;

/// <summary>Password reset routes.</summary>
[ApiController]
[Route("api/auth")]
[Tags("Auth")]
public sealed class PasswordResetController(PasswordResetService passwords) : ControllerBase
{
    /// <summary>Emails a reset link if the account exists.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <param name="request">Email.</param>
    /// <returns>The documented response.</returns>
    [HttpPost("forgot-password", Name = "authForgotPassword")]
    [AllowAnonymous] // REF: CON-002 §1 (anon)
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    [ProducesResponseType<AcceptedDto>(StatusCodes.Status202Accepted, "application/json")]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest request, CancellationToken cancellationToken)
    {
        return Accepted(await passwords.ForgotAsync(request, cancellationToken));
    }

    /// <summary>Sets a new password from an emailed token.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <param name="request">Email, token and new password.</param>
    /// <returns>The documented response.</returns>
    [HttpPost("reset-password", Name = "authResetPassword")]
    [AllowAnonymous] // REF: CON-002 §1 (anon)
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProblemResponse(StatusCodes.Status400BadRequest)]
    [ProblemResponse(StatusCodes.Status422UnprocessableEntity)]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        await passwords.ResetAsync(request, cancellationToken);
        return NoContent();
    }
}
