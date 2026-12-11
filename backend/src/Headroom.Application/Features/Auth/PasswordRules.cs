using Headroom.Application.Abstractions;
using Headroom.Application.Exceptions;

namespace Headroom.Application.Features.Auth;

/// <summary>The NIST SP 800-63B password policy of CON-001 §2.5: length only, plus a breach check.</summary>
public static class PasswordRules
{
    /// <summary>Minimum length.</summary>
    public const int MinLength = 12;

    /// <summary>Maximum length.</summary>
    public const int MaxLength = 128;

    /// <summary>Rejects a breached password with a field error.</summary>
    /// <param name="checker">Breach checker (fails open).</param>
    /// <param name="password">Candidate.</param>
    /// <param name="field">camelCase request field for the 422 <c>errors</c> map.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task.</returns>
    /// <exception cref="DomainValidationException">The password is breached.</exception>
    public static async Task EnsureNotBreachedAsync(
        this IPwnedPasswordChecker checker, string password, string field, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(checker);
        if (await checker.IsBreachedAsync(password, cancellationToken))
        {
            throw DomainValidationException.ForField(
                field, "This password has appeared in a data breach. Choose a different one.");
        }
    }
}
