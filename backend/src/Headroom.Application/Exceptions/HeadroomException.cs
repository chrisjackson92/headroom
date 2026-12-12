namespace Headroom.Application.Exceptions;

/// <summary>
/// Base type for expected, client-meaningful failures (GOV-003 §9.5, GOV-004). The global exception handler
/// maps each subtype to an RFC 9457 response carrying <see cref="Code"/>. The message is safe to show to the
/// client and must never contain secrets, tokens, SQL or provider raw errors (CON-001 §3.2).
/// </summary>
public abstract class HeadroomException : Exception
{
    /// <summary>Creates the exception.</summary>
    /// <param name="code">Stable error code from <see cref="ErrorCodes"/>.</param>
    /// <param name="message">Client-safe detail.</param>
    /// <param name="innerException">Optional cause.</param>
    protected HeadroomException(string code, string message, Exception? innerException = null)
        : base(message, innerException)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        Code = code;
    }

    /// <summary>Stable machine-readable error code.</summary>
    public string Code { get; }
}

/// <summary>The resource does not exist or belongs to another user (CON-001 §3.2: never 403).</summary>
public sealed class NotFoundException(string message)
    : HeadroomException(ErrorCodes.NotFound, message);

/// <summary>The request conflicts with current state.</summary>
/// <param name="message">Client-safe detail.</param>
/// <param name="code"><see cref="ErrorCodes.Conflict"/> or a CON-002 specialization such as <see cref="ErrorCodes.MonthClosed"/>.</param>
public sealed class ConflictException(string message, string code = ErrorCodes.Conflict)
    : HeadroomException(code, message);

/// <summary>The request carries no valid proof of who sent it (e.g. a webhook with a bad signature).</summary>
/// <param name="message">Client-safe detail.</param>
public sealed class UnauthenticatedException(string message)
    : HeadroomException(ErrorCodes.Unauthenticated, message);

/// <summary>The signed-in user may not perform the action.</summary>
/// <param name="message">Client-safe detail.</param>
/// <param name="code"><see cref="ErrorCodes.Forbidden"/> or a CON-001 specialization.</param>
public sealed class ForbiddenException(string message, string code = ErrorCodes.Forbidden)
    : HeadroomException(code, message);

/// <summary>The request cannot be processed as sent (e.g. a missing antiforgery token).</summary>
public sealed class BadRequestException(string message)
    : HeadroomException(ErrorCodes.BadRequest, message);

/// <summary>Sign-in credentials were rejected. Deliberately silent about why (CON-001 §2.3).</summary>
public sealed class InvalidCredentialsException(string message)
    : HeadroomException(ErrorCodes.InvalidCredentials, message);

/// <summary>A token supplied in a link is invalid or expired.</summary>
public sealed class InvalidTokenException(string message)
    : HeadroomException(ErrorCodes.InvalidToken, message);

/// <summary>The provider requires the user to re-authenticate (Plaid <c>ITEM_LOGIN_REQUIRED</c>).</summary>
public sealed class ProviderReauthRequiredException(string message, Exception? innerException = null)
    : HeadroomException(ErrorCodes.ConnectionReauthRequired, message, innerException);

/// <summary>The provider is unreachable or failing.</summary>
public sealed class ProviderUnavailableException(string message, Exception? innerException = null)
    : HeadroomException(ErrorCodes.ProviderUnavailable, message, innerException);

/// <summary>Business validation failed; rendered as 422 with an <c>errors</c> map (CON-001 §3.1).</summary>
public sealed class DomainValidationException : HeadroomException
{
    /// <summary>Creates the exception.</summary>
    /// <param name="errors">Field path (camelCase JSON path) to messages.</param>
    public DomainValidationException(IReadOnlyDictionary<string, string[]> errors)
        : base(ErrorCodes.ValidationFailed, "One or more fields failed validation.")
    {
        ArgumentNullException.ThrowIfNull(errors);
        Errors = errors;
    }

    /// <summary>Field path to messages.</summary>
    public IReadOnlyDictionary<string, string[]> Errors { get; }

    /// <summary>A failure of one field.</summary>
    /// <param name="field">camelCase JSON path.</param>
    /// <param name="message">Client-safe message.</param>
    /// <returns>The exception.</returns>
    public static DomainValidationException ForField(string field, string message) =>
        new(new Dictionary<string, string[]>(StringComparer.Ordinal) { [field] = [message] });
}
