namespace Headroom.Application.Exceptions;

/// <summary>
/// Stable machine-readable error codes from CON-001 §3.2 and CON-002 "Error Codes Added by This Contract".
/// The Api layer maps each code to an HTTP status; Application code never deals in HTTP.
/// </summary>
public static class ErrorCodes
{
    /// <summary>Malformed request.</summary>
    public const string BadRequest = "bad_request";

    /// <summary>Invalid or expired token in a link.</summary>
    public const string InvalidToken = "invalid_token";

    /// <summary>Not signed in or session expired.</summary>
    public const string Unauthenticated = "unauthenticated";

    /// <summary>Bad credentials, including lockout.</summary>
    public const string InvalidCredentials = "invalid_credentials";

    /// <summary>Signed in but not allowed.</summary>
    public const string Forbidden = "forbidden";

    /// <summary>Action needs MFA enrollment.</summary>
    public const string MfaRequiredForAction = "mfa_required_for_action";

    /// <summary>Real linking is not enabled for this user.</summary>
    public const string RealLinkingDisabled = "real_linking_disabled";

    /// <summary>Email not confirmed.</summary>
    public const string EmailUnconfirmed = "email_unconfirmed";

    /// <summary>The demo user called a protected route.</summary>
    public const string DemoRestricted = "demo_restricted";

    /// <summary>Not found or not owned.</summary>
    public const string NotFound = "not_found";

    /// <summary>Generic conflict.</summary>
    public const string Conflict = "conflict";

    /// <summary>Institution already linked.</summary>
    public const string DuplicateConnection = "duplicate_connection";

    /// <summary>Category is referenced; archive instead.</summary>
    public const string CategoryInUse = "category_in_use";

    /// <summary>Budget month is closed.</summary>
    public const string MonthClosed = "month_closed";

    /// <summary>Provider needs the user to re-authenticate.</summary>
    public const string ConnectionReauthRequired = "connection_reauth_required";

    /// <summary>Validation failed.</summary>
    public const string ValidationFailed = "validation_failed";

    /// <summary>Provider unavailable.</summary>
    public const string ProviderUnavailable = "provider_unavailable";

    /// <summary>Rate limited.</summary>
    public const string RateLimited = "rate_limited";

    /// <summary>Unhandled server error.</summary>
    public const string InternalError = "internal_error";
}
