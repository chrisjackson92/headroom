// SECURITY-CRITICAL: requires independent review
// Forgot and reset password (CON-001 §2.4, §2.5). A reset clears the lockout and, by rotating the security stamp,
// ends every session.
using Headroom.Application.Abstractions;
using Headroom.Application.Exceptions;
using Headroom.Application.Features.Security;
using Headroom.Domain.Common;

namespace Headroom.Application.Features.Auth;

/// <summary>Password recovery.</summary>
public sealed class PasswordResetService(
    IAppDbContext db,
    IUserAccounts accounts,
    IPwnedPasswordChecker pwned,
    IAccountMailer mailer,
    LockoutGuard lockout,
    AuditLog audit)
{
    /// <summary>The only body <c>forgot-password</c> returns.</summary>
    public static readonly AcceptedDto ForgotAccepted =
        new("If that address has an account, we have sent it a reset link.");

    private const string InvalidLink = "This reset link is invalid or has expired.";

    /// <summary>Emails a reset link when the account exists.</summary>
    /// <param name="request">Email.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns><see cref="ForgotAccepted"/>.</returns>
    public async Task<AcceptedDto> ForgotAsync(ForgotPasswordRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var user = await accounts.FindByEmailAsync(request.Email.Trim(), cancellationToken);
        if (user is { IsDemo: false })
        {
            var token = await accounts.CreatePasswordResetTokenAsync(user.Id, cancellationToken);
            mailer.QueuePasswordReset(user.Email, token);
        }

        audit.Note(AuditEventType.PasswordResetRequested, user?.Id, request.Email);
        await db.SaveChangesAsync(cancellationToken);
        return ForgotAccepted;
    }

    /// <summary>Sets a new password from an emailed token.</summary>
    /// <param name="request">Validated request.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task.</returns>
    /// <exception cref="InvalidTokenException">Unknown account, or the token is invalid, used or expired.</exception>
    public async Task ResetAsync(ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        await pwned.EnsureNotBreachedAsync(request.NewPassword, "newPassword", cancellationToken);

        var user = await accounts.FindByEmailAsync(request.Email.Trim(), cancellationToken);
        if (user is null || user.IsDemo)
        {
            throw new InvalidTokenException(InvalidLink);
        }

        var reset = await accounts.ExecuteLockedAsync(
            user.Id,
            async current =>
            {
                if (!await accounts.ResetPasswordAsync(current.Id, request.Token, request.NewPassword, cancellationToken))
                {
                    return false;
                }

                await lockout.ClearAfterResetAsync(current, cancellationToken);
                audit.Success(AuditEventType.PasswordChanged, current.Id, detail: new { Via = "reset" });
                return true;
            },
            cancellationToken);

        if (!reset)
        {
            throw new InvalidTokenException(InvalidLink);
        }
    }
}
