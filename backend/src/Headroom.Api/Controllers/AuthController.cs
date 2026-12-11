// SECURITY-CRITICAL: requires independent review
// Authentication routes (CON-001 §2, CON-002 §1). Contract stubs: every action answers 501 until its task lands
// (EVO-002 item 3). `demo` is not part of this sprint.
using Headroom.Api.Http;
using Headroom.Api.Middleware;
using Headroom.Application.Features.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Headroom.Api.Controllers;

/// <summary>Authentication routes.</summary>
[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    /// <summary>Issues the <c>XSRF-TOKEN</c> cookie.</summary>
    /// <returns>501 until implemented.</returns>
    [HttpGet("csrf", Name = "authCsrf")]
    [AllowAnonymous] // REF: CON-002 §1 (anon)
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public IActionResult Csrf() => this.NotImplementedStub();

    /// <summary>Registers an account; the answer never reveals whether the email exists.</summary>
    /// <param name="request">Registration.</param>
    /// <returns>501 until implemented.</returns>
    [HttpPost("register", Name = "authRegister")]
    [AllowAnonymous] // REF: CON-002 §1 (anon)
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    [ProducesResponseType<AcceptedDto>(StatusCodes.Status202Accepted, "application/json")]
    [ProblemResponse(StatusCodes.Status422UnprocessableEntity)]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public IActionResult Register(RegisterRequest request) => this.NotImplementedStub();

    /// <summary>Confirms an email address.</summary>
    /// <param name="request">User ID and token.</param>
    /// <returns>501 until implemented.</returns>
    [HttpPost("confirm-email", Name = "authConfirmEmail")]
    [AllowAnonymous] // REF: CON-002 §1 (anon)
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProblemResponse(StatusCodes.Status400BadRequest)]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public IActionResult ConfirmEmail(ConfirmEmailRequest request) => this.NotImplementedStub();

    /// <summary>Sends the confirmation email again.</summary>
    /// <param name="request">Email.</param>
    /// <returns>501 until implemented.</returns>
    [HttpPost("resend-confirmation", Name = "authResendConfirmation")]
    [AllowAnonymous] // REF: CON-002 §1 (anon)
    [ProducesResponseType<AcceptedDto>(StatusCodes.Status202Accepted, "application/json")]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public IActionResult ResendConfirmation(ResendConfirmationRequest request) => this.NotImplementedStub();

    /// <summary>Signs in with email and password.</summary>
    /// <param name="request">Credentials.</param>
    /// <returns>501 until implemented.</returns>
    [HttpPost("login", Name = "authLogin")]
    [AllowAnonymous] // REF: CON-002 §1 (anon)
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    [ProducesResponseType<LoginResultDto>(StatusCodes.Status200OK, "application/json")]
    [ProblemResponse(StatusCodes.Status401Unauthorized)]
    [ProblemResponse(StatusCodes.Status403Forbidden)]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public IActionResult Login(LoginRequest request) => this.NotImplementedStub();

    /// <summary>Completes sign-in with a second factor (needs the two-factor cookie).</summary>
    /// <param name="request">Code or recovery code.</param>
    /// <returns>501 until implemented.</returns>
    [HttpPost("login/mfa", Name = "authLoginMfa")]
    [AllowAnonymous] // REF: CON-002 §1 (anon, 2FA cookie)
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    [ProducesResponseType<LoginResultDto>(StatusCodes.Status200OK, "application/json")]
    [ProblemResponse(StatusCodes.Status401Unauthorized)]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public IActionResult LoginMfa(LoginMfaRequest request) => this.NotImplementedStub();

    /// <summary>Ends the session.</summary>
    /// <returns>501 until implemented.</returns>
    [HttpPost("logout", Name = "authLogout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProblemResponse(StatusCodes.Status401Unauthorized)]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public IActionResult Logout() => this.NotImplementedStub();

    /// <summary>The signed-in user.</summary>
    /// <returns>501 until implemented.</returns>
    [HttpGet("me", Name = "authMe")]
    [ProducesResponseType<MeDto>(StatusCodes.Status200OK, "application/json")]
    [ProblemResponse(StatusCodes.Status401Unauthorized)]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public IActionResult Me() => this.NotImplementedStub();

    /// <summary>Emails a reset link if the account exists.</summary>
    /// <param name="request">Email.</param>
    /// <returns>501 until implemented.</returns>
    [HttpPost("forgot-password", Name = "authForgotPassword")]
    [AllowAnonymous] // REF: CON-002 §1 (anon)
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    [ProducesResponseType<AcceptedDto>(StatusCodes.Status202Accepted, "application/json")]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public IActionResult ForgotPassword(ForgotPasswordRequest request) => this.NotImplementedStub();

    /// <summary>Sets a new password from an emailed token.</summary>
    /// <param name="request">Email, token and new password.</param>
    /// <returns>501 until implemented.</returns>
    [HttpPost("reset-password", Name = "authResetPassword")]
    [AllowAnonymous] // REF: CON-002 §1 (anon)
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProblemResponse(StatusCodes.Status400BadRequest)]
    [ProblemResponse(StatusCodes.Status422UnprocessableEntity)]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public IActionResult ResetPassword(ResetPasswordRequest request) => this.NotImplementedStub();
}
