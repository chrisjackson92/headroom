// SECURITY-CRITICAL: requires independent review
// CON-002 §1: sign-in, second factor and sign-out. Thin: behaviour is in SignInService.
using Headroom.Api.Http;
using Headroom.Api.Middleware;
using Headroom.Application.Features.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Headroom.Api.Controllers;

/// <summary>Sign-in routes.</summary>
[ApiController]
[Route("api/auth")]
[Tags("Auth")]
public sealed class SignInController(SignInService signIn) : ControllerBase
{
    /// <summary>Signs in with email and password.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <param name="request">Credentials.</param>
    /// <returns>The documented response.</returns>
    [HttpPost("login", Name = "authLogin")]
    [AllowAnonymous] // REF: CON-002 §1 (anon)
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    [ProducesResponseType<LoginResultDto>(StatusCodes.Status200OK, "application/json")]
    [ProblemResponse(StatusCodes.Status401Unauthorized)]
    [ProblemResponse(StatusCodes.Status403Forbidden)]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        return Ok(await signIn.LoginAsync(request, cancellationToken));
    }

    /// <summary>Completes sign-in with a second factor (needs the two-factor cookie).</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <param name="request">Code or recovery code.</param>
    /// <returns>The documented response.</returns>
    [HttpPost("login/mfa", Name = "authLoginMfa")]
    [AllowAnonymous] // REF: CON-002 §1 (anon, 2FA cookie)
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    [ProducesResponseType<LoginResultDto>(StatusCodes.Status200OK, "application/json")]
    [ProblemResponse(StatusCodes.Status401Unauthorized)]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> LoginMfa(LoginMfaRequest request, CancellationToken cancellationToken)
    {
        return Ok(await signIn.LoginMfaAsync(request, cancellationToken));
    }

    /// <summary>Ends the session.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The documented response.</returns>
    [HttpPost("logout", Name = "authLogout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProblemResponse(StatusCodes.Status401Unauthorized)]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        await signIn.LogoutAsync(cancellationToken);
        return NoContent();
    }
}
