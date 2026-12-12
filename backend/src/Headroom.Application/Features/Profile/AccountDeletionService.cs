// SECURITY-CRITICAL: requires independent review (irreversible; deletes every row a user owns)
// DELETE /api/me (CON-002 §2, PRJ-001 §9 #12). Reading guide:
//   1. Under the user's row lock: not the demo user, not locked out, password right, and the authenticator code
//      right when MFA is on. Wrong answers count toward lockout exactly like a sign-in (CON-001 §2.4).
//   2. Outside the lock (it calls out to providers): revoke every live connection at its provider. A provider
//      failure is logged and does not stop the deletion; the credential is destroyed with its row either way.
//   3. Remove the email address from the user's audit rows, delete the user (every user-owned table cascades),
//      and record one account_deleted event with no user. Audit rows otherwise stay until the 13-month purge.
//   4. End the session. Deletion is complete when the request returns, inside the 30 days PRJ-001 allows.
using Headroom.Application.Abstractions;
using Headroom.Application.Exceptions;
using Headroom.Application.Features.Connections;
using Headroom.Application.Features.Security;
using Headroom.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Headroom.Application.Features.Profile;

/// <summary>Deletes the signed-in user's account and data.</summary>
public sealed class AccountDeletionService(
    IAppDbContext db,
    IUserAccounts accounts,
    ISessionManager sessions,
    IAccountMailer mailer,
    LockoutGuard lockout,
    ConnectionRevoker revoker,
    AuditLog audit,
    ICurrentUser currentUser)
{
    private const string CodeField = "code";

    private Guid UserId => currentUser.UserId
        ?? throw new InvalidOperationException("Account deletion needs a signed-in user.");

    /// <summary>Deletes the account.</summary>
    /// <param name="request">Password, and the authenticator code when MFA is on.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task.</returns>
    /// <exception cref="InvalidCredentialsException">Wrong password or code, or locked out.</exception>
    /// <exception cref="DomainValidationException">MFA is on and no code was sent.</exception>
    /// <exception cref="ForbiddenException">The demo user.</exception>
    public async Task DeleteAsync(DeleteAccountRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var userId = UserId;

        var (verdict, notice) = await accounts.ExecuteLockedAsync(userId, user => VerifyAsync(user, request, cancellationToken), cancellationToken);
        if (notice is not null)
        {
            mailer.QueueLockoutNotice(notice);
        }

        switch (verdict)
        {
            case Verdict.Demo:
                throw new ForbiddenException("The demo account cannot be deleted.", ErrorCodes.DemoRestricted);
            case Verdict.CodeMissing:
                throw DomainValidationException.ForField(CodeField, "Enter your authenticator code to delete your account.");
            case Verdict.Rejected:
                throw new InvalidCredentialsException("The password or code is incorrect.");
        }

        var connections = await db.Connections.AsNoTracking().ToListAsync(cancellationToken);
        var revoked = 0;
        foreach (var connection in connections.Where(c => c.Status != ConnectionStatus.Disconnected))
        {
            revoked += await revoker.TryRevokeAsync(connection, cancellationToken) ? 1 : 0;
        }

        await db.AuditEvents.ExecuteUpdateAsync(s => s.SetProperty(e => e.AttemptedEmail, (string?)null), cancellationToken);
        await accounts.DeleteAsync(userId, cancellationToken);

        // No user any more: the event keeps only what is needed to show that a deletion happened.
        audit.Success(AuditEventType.AccountDeleted, null, detail: new { connections = connections.Count, revoked_at_provider = revoked });
        await db.SaveChangesAsync(CancellationToken.None);
        await sessions.SignOutAsync();
    }

    private async Task<(Verdict, LockoutNotice?)> VerifyAsync(UserAccount user, DeleteAccountRequest request, CancellationToken cancellationToken)
    {
        if (user.IsDemo)
        {
            return (Verdict.Demo, null);
        }

        if (lockout.IsLocked(user))
        {
            audit.Failure(AuditEventType.AccountDeleted, user.Id, AuditFailureReason.LockedOut);
            return (Verdict.Rejected, null);
        }

        if (!await accounts.CheckPasswordAsync(user.Id, request.Password, cancellationToken))
        {
            audit.Failure(AuditEventType.AccountDeleted, user.Id, AuditFailureReason.BadPassword);
            return (Verdict.Rejected, await lockout.RecordFailureAsync(user, cancellationToken));
        }

        if (user.MfaEnabled)
        {
            if (string.IsNullOrWhiteSpace(request.Code))
            {
                return (Verdict.CodeMissing, null);
            }

            if (!await accounts.VerifyTotpAsync(user.Id, request.Code, cancellationToken))
            {
                audit.Failure(AuditEventType.AccountDeleted, user.Id, AuditFailureReason.MfaFailed);
                return (Verdict.Rejected, await lockout.RecordFailureAsync(user, cancellationToken));
            }
        }

        await lockout.ResetFailureCountAsync(user, cancellationToken);
        return (Verdict.Confirmed, null);
    }

    private enum Verdict
    {
        Confirmed,
        Rejected,
        CodeMissing,
        Demo,
    }
}
