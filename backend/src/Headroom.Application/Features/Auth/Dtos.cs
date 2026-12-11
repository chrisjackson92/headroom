// Request and response bodies of /api/auth (CON-002 §1). Records are positional so a missing required field is a
// 422 field error from model validation, not a deserialization failure.
using Headroom.Application.Common;

namespace Headroom.Application.Features.Auth;

/// <summary>Body of <c>POST /api/auth/register</c>.</summary>
/// <param name="Email">Email address; also the sign-in name.</param>
/// <param name="Password">Password (CON-001 §2.5).</param>
/// <param name="DisplayName">Name shown in the app, at most 80 characters.</param>
/// <param name="TimeZone">IANA time zone ID.</param>
public sealed record RegisterRequest(string Email, string Password, string DisplayName, string TimeZone);

/// <summary>A 202 body that is the same whatever happened (CON-001 §2.5: no account enumeration).</summary>
/// <param name="Message">Always the same generic text for a given route.</param>
public sealed record AcceptedDto(string Message);

/// <summary>Body of <c>POST /api/auth/confirm-email</c>.</summary>
/// <param name="UserId">User ID from the emailed link.</param>
/// <param name="Token">Token from the emailed link.</param>
public sealed record ConfirmEmailRequest(Guid UserId, string Token);

/// <summary>Body of <c>POST /api/auth/resend-confirmation</c>.</summary>
/// <param name="Email">Email address.</param>
public sealed record ResendConfirmationRequest(string Email);

/// <summary>Body of <c>POST /api/auth/login</c>.</summary>
/// <param name="Email">Email address.</param>
/// <param name="Password">Password.</param>
public sealed record LoginRequest(string Email, string Password);

/// <summary>Body of <c>POST /api/auth/login/mfa</c>. Exactly one of the two fields.</summary>
/// <param name="Code">Six-digit authenticator code.</param>
/// <param name="RecoveryCode">Single-use recovery code.</param>
public sealed record LoginMfaRequest(
    [property: OptionalField] string? Code = null,
    [property: OptionalField] string? RecoveryCode = null);

/// <summary>Body of <c>POST /api/auth/forgot-password</c>.</summary>
/// <param name="Email">Email address.</param>
public sealed record ForgotPasswordRequest(string Email);

/// <summary>Body of <c>POST /api/auth/reset-password</c>.</summary>
/// <param name="Email">Email address from the emailed link.</param>
/// <param name="Token">Token from the emailed link.</param>
/// <param name="NewPassword">New password (CON-001 §2.5).</param>
public sealed record ResetPasswordRequest(string Email, string Token, string NewPassword);

/// <summary>How far sign-in got (CON-002 §1).</summary>
public enum LoginStatus
{
    /// <summary>A session was issued; <c>user</c> is present.</summary>
    SignedIn,

    /// <summary>The password was accepted; a second factor is needed.</summary>
    MfaRequired,
}

/// <summary>Result of a sign-in step.</summary>
/// <param name="Status">Outcome.</param>
/// <param name="User">The signed-in user, or <c>null</c> when a second factor is needed.</param>
public sealed record LoginResultDto(LoginStatus Status, MeDto? User);

/// <summary>The signed-in user (CON-002 §1).</summary>
/// <param name="Id">User ID.</param>
/// <param name="Email">Email address.</param>
/// <param name="DisplayName">Display name.</param>
/// <param name="TimeZone">IANA time zone ID.</param>
/// <param name="IsDemo">The shared demo user.</param>
/// <param name="IsAdmin">Has the <c>admin</c> role.</param>
/// <param name="EmailConfirmed">Email address confirmed.</param>
/// <param name="MfaEnabled">TOTP enrolled.</param>
/// <param name="RealLinkingEnabled">Allowlisted for production providers.</param>
/// <param name="BudgetWizardCompleted">Budget setup wizard finished.</param>
public sealed record MeDto(
    Guid Id,
    string Email,
    string DisplayName,
    string TimeZone,
    bool IsDemo,
    bool IsAdmin,
    bool EmailConfirmed,
    bool MfaEnabled,
    bool RealLinkingEnabled,
    bool BudgetWizardCompleted);
