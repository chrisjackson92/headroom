// SECURITY-CRITICAL: requires independent review
// Sign-in, second factor and sign-out (CON-001 §2.3, §2.4, §2.6). Reading guide:
//   LoginAsync    → unknown/demo: fake hash, 401 → under the user row lock: verify, locked?, wrong?, unconfirmed?,
//                   second factor?, success → after commit: lockout email, session.
//   LoginMfaAsync → two-factor cookie → under the same lock: locked?, code or recovery code → session.
// Rules a reviewer should check: a locked account answers exactly like a wrong password; counters are only reset
// after ALL factors pass, so knowing the password does not give unlimited code guesses; every path writes one
// audit row for the attempt.
using Headroom.Application.Abstractions;
using Headroom.Application.Exceptions;
using Headroom.Application.Features.Security;
using Headroom.Domain.Common;

namespace Headroom.Application.Features.Auth;

/// <summary>Sign-in flows.</summary>
public sealed class SignInService(
    IAppDbContext db,
    IUserAccounts accounts,
    ISessionManager sessions,
    IAccountMailer mailer,
    LockoutGuard lockout,
    AuditLog audit,
    ICurrentUser currentUser,
    MeReader me)
{
    private const string BadCredentials = "The email or password is incorrect.";
    private const string BadCode = "The code is incorrect.";

    private enum Verdict
    {
        Rejected,
        Unconfirmed,
        MfaRequired,
        SignedIn,
    }

    /// <summary>The password step.</summary>
    /// <param name="request">Credentials.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Signed in, or a second factor is required.</returns>
    /// <exception cref="InvalidCredentialsException">Unknown email, wrong password or locked out.</exception>
    /// <exception cref="ForbiddenException">Correct password, email not confirmed.</exception>
    public async Task<LoginResultDto> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var user = await accounts.FindByEmailAsync(request.Email.Trim(), cancellationToken);
        if (user is null || user.IsDemo)
        {
            // CON-001 §2.4: the demo user has no password sign-in and is never locked out.
            accounts.SimulatePasswordWork(request.Password);
            var reason = user is null ? AuditFailureReason.UnknownUser : AuditFailureReason.BadPassword;
            audit.Failure(AuditEventType.LoginAttempt, user?.Id, reason, request.Email);
            await db.SaveChangesAsync(cancellationToken);
            throw new InvalidCredentialsException(BadCredentials);
        }

        var (verdict, notice) = await accounts.ExecuteLockedAsync(
            user.Id,
            current => CheckPasswordStepAsync(current, request, cancellationToken),
            cancellationToken);

        if (notice is not null)
        {
            mailer.QueueLockoutNotice(notice);
        }

        switch (verdict)
        {
            case Verdict.SignedIn:
                return await CompleteAsync(user.Id, cancellationToken);
            case Verdict.MfaRequired:
                await sessions.BeginMfaAsync(user);
                return new LoginResultDto(LoginStatus.MfaRequired, null);
            case Verdict.Unconfirmed:
                throw new ForbiddenException("Confirm your email address to sign in.", ErrorCodes.EmailUnconfirmed);
            default:
                throw new InvalidCredentialsException(BadCredentials);
        }
    }

    /// <summary>The second-factor step.</summary>
    /// <param name="request">Exactly one of code and recovery code.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Signed in.</returns>
    /// <exception cref="InvalidCredentialsException">No pending sign-in, locked out, or wrong code.</exception>
    public async Task<LoginResultDto> LoginMfaAsync(LoginMfaRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var pending = await sessions.GetPendingMfaAsync();
        var user = pending is null ? null : await accounts.FindByIdAsync(pending.UserId, cancellationToken);
        if (pending is null || user is null || user.SecurityStamp != pending.SecurityStamp)
        {
            audit.Failure(AuditEventType.MfaChallenge, user?.Id, AuditFailureReason.MfaFailed);
            await db.SaveChangesAsync(cancellationToken);
            throw new InvalidCredentialsException(BadCode);
        }

        var (verdict, notice) = await accounts.ExecuteLockedAsync(
            user.Id,
            current => CheckSecondFactorAsync(current, request, cancellationToken),
            cancellationToken);

        if (notice is not null)
        {
            mailer.QueueLockoutNotice(notice);
        }

        return verdict == Verdict.SignedIn
            ? await CompleteAsync(user.Id, cancellationToken)
            : throw new InvalidCredentialsException(BadCode);
    }

    /// <summary>Ends the session.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task.</returns>
    public async Task LogoutAsync(CancellationToken cancellationToken)
    {
        audit.Success(AuditEventType.Logout, currentUser.UserId);
        await db.SaveChangesAsync(cancellationToken);
        await sessions.SignOutAsync();
    }

    private async Task<(Verdict Verdict, LockoutNotice? Notice)> CheckPasswordStepAsync(
        UserAccount user, LoginRequest request, CancellationToken cancellationToken)
    {
        // The password is verified even while locked, so a locked account costs the same time as a wrong password.
        var matches = await accounts.CheckPasswordAsync(user.Id, request.Password, cancellationToken);
        if (lockout.IsLocked(user))
        {
            audit.Failure(AuditEventType.LoginAttempt, user.Id, AuditFailureReason.LockedOut, request.Email);
            return (Verdict.Rejected, null);
        }

        if (!matches)
        {
            audit.Failure(AuditEventType.LoginAttempt, user.Id, AuditFailureReason.BadPassword, request.Email);
            return (Verdict.Rejected, await lockout.RecordFailureAsync(user, cancellationToken));
        }

        if (!user.EmailConfirmed)
        {
            audit.Failure(AuditEventType.LoginAttempt, user.Id, AuditFailureReason.EmailUnconfirmed, request.Email);
            return (Verdict.Unconfirmed, null);
        }

        if (user.MfaEnabled)
        {
            audit.Success(AuditEventType.LoginAttempt, user.Id, request.Email, new { Mfa = "required" });
            return (Verdict.MfaRequired, null);
        }

        await lockout.RecordSignInAsync(user, cancellationToken);
        audit.Success(AuditEventType.LoginAttempt, user.Id, request.Email);
        return (Verdict.SignedIn, null);
    }

    private async Task<(Verdict Verdict, LockoutNotice? Notice)> CheckSecondFactorAsync(
        UserAccount user, LoginMfaRequest request, CancellationToken cancellationToken)
    {
        if (lockout.IsLocked(user))
        {
            audit.Failure(AuditEventType.MfaChallenge, user.Id, AuditFailureReason.LockedOut);
            return (Verdict.Rejected, null);
        }

        var usesRecoveryCode = request.RecoveryCode is not null;
        var matches = usesRecoveryCode
            ? await accounts.RedeemRecoveryCodeAsync(user.Id, request.RecoveryCode!, cancellationToken)
            : await accounts.VerifyTotpAsync(user.Id, request.Code ?? string.Empty, cancellationToken);
        if (!matches)
        {
            audit.Failure(AuditEventType.MfaChallenge, user.Id, AuditFailureReason.MfaFailed);
            return (Verdict.Rejected, await lockout.RecordFailureAsync(user, cancellationToken));
        }

        await lockout.RecordSignInAsync(user, cancellationToken);
        audit.Success(AuditEventType.MfaChallenge, user.Id);
        if (usesRecoveryCode)
        {
            audit.Success(AuditEventType.RecoveryCodeUsed, user.Id);
        }

        return (Verdict.SignedIn, null);
    }

    private async Task<LoginResultDto> CompleteAsync(Guid userId, CancellationToken cancellationToken)
    {
        await sessions.SignInAsync(userId, cancellationToken);
        return new LoginResultDto(LoginStatus.SignedIn, await me.ReadAsync(userId, cancellationToken));
    }
}
