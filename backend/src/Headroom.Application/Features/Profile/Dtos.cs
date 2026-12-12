// Request and response bodies of /api/me (CON-002 §2).
using Headroom.Application.Common;

namespace Headroom.Application.Features.Profile;

/// <summary>Body of <c>PATCH /api/me</c>. An omitted field is unchanged.</summary>
/// <param name="DisplayName">New display name.</param>
/// <param name="TimeZone">New IANA time zone ID.</param>
public sealed record UpdateMeRequest(
    [property: OptionalField] string? DisplayName = null,
    [property: OptionalField] string? TimeZone = null);

/// <summary>Body of <c>POST /api/me/change-password</c>.</summary>
/// <param name="CurrentPassword">Current password.</param>
/// <param name="NewPassword">New password (CON-001 §2.5).</param>
public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);

/// <summary>Response of <c>GET /api/me/mfa</c>.</summary>
/// <param name="Enabled">TOTP enrolled.</param>
/// <param name="RecoveryCodesRemaining">Unused recovery codes.</param>
public sealed record MfaStatusDto(bool Enabled, int RecoveryCodesRemaining);

/// <summary>Response of <c>POST /api/me/mfa/setup</c>.</summary>
/// <param name="SharedKey">Base32 key for manual entry.</param>
/// <param name="AuthenticatorUri"><c>otpauth://</c> URI for a QR code.</param>
public sealed record MfaSetupDto(string SharedKey, string AuthenticatorUri);

/// <summary>Body of <c>POST /api/me/mfa/enable</c> and <c>/recovery-codes</c>.</summary>
/// <param name="Code">Six-digit authenticator code.</param>
public sealed record MfaCodeRequest(string Code);

/// <summary>Newly generated recovery codes, shown once.</summary>
/// <param name="RecoveryCodes">The codes.</param>
public sealed record RecoveryCodesDto(IReadOnlyList<string> RecoveryCodes);

/// <summary>Body of <c>POST /api/me/mfa/disable</c>.</summary>
/// <param name="Password">Current password.</param>
/// <param name="Code">Six-digit authenticator code.</param>
public sealed record MfaDisableRequest(string Password, string Code);

/// <summary>Outcome of a security event.</summary>
public enum SecurityEventOutcome
{
    /// <summary>Succeeded.</summary>
    Success,

    /// <summary>Failed.</summary>
    Failure,
}

/// <summary>One entry of the user's security history. The internal failure reason is never exposed.</summary>
/// <param name="Id">Event ID.</param>
/// <param name="OccurredAt">When it happened (UTC).</param>
/// <param name="EventType">Event type in camelCase, e.g. <c>loginAttempt</c>.</param>
/// <param name="Outcome">Success or failure, when applicable.</param>
/// <param name="IpAddress">Client IP address.</param>
/// <param name="UserAgent">Client user agent.</param>
public sealed record SecurityEventDto(
    Guid Id,
    DateTimeOffset OccurredAt,
    string EventType,
    SecurityEventOutcome? Outcome,
    string? IpAddress,
    string? UserAgent);

/// <summary>Body of <c>DELETE /api/me</c> (CON-002 §2).</summary>
/// <param name="Password">Current password.</param>
/// <param name="Code">Authenticator code; required when MFA is enabled.</param>
public sealed record DeleteAccountRequest(string Password, [property: OptionalField] string? Code = null);
