// SECURITY-CRITICAL: requires independent review
// Applies CON-001 §2.4 to a user row. Every method except IsLocked must run inside
// IUserAccounts.ExecuteLockedAsync so concurrent attempts cannot lose a failure.
using Headroom.Application.Abstractions;
using Headroom.Domain.Common;
using Headroom.Domain.Security;

namespace Headroom.Application.Features.Security;

/// <summary>Failure counting and progressive lockout.</summary>
public sealed class LockoutGuard(IUserAccounts accounts, AuditLog audit, IRequestMetadata request, TimeProvider time)
{
    /// <summary>Whether the account is locked now. Identity's own check is not used (it ignores TimeProvider).</summary>
    /// <param name="user">User.</param>
    /// <returns><c>true</c> while locked.</returns>
    public bool IsLocked(UserAccount user)
    {
        ArgumentNullException.ThrowIfNull(user);
        return user.LockoutEnd is { } end && end > time.GetUtcNow();
    }

    /// <summary>Counts a failed password or second factor, starting a lockout at the threshold.</summary>
    /// <param name="user">User as read under the row lock; not locked out.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The notice to email if this failure started a lockout, else <c>null</c>.</returns>
    public async Task<LockoutNotice?> RecordFailureAsync(UserAccount user, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(user);
        var failures = user.AccessFailedCount + 1;
        if (failures < LockoutPolicy.FailureThreshold)
        {
            await accounts.SetLockoutAsync(
                user.Id,
                new LockoutState(failures, user.LockoutEnd, user.LockoutCount, user.LastLockoutAt),
                cancellationToken);
            return null;
        }

        var now = time.GetUtcNow();
        var step = LockoutPolicy.Next(user.LockoutCount, user.LastLockoutAt, now);
        await accounts.SetLockoutAsync(user.Id, new LockoutState(0, now + step.Duration, step.Count, now), cancellationToken);
        audit.Note(
            AuditEventType.LockoutStarted,
            user.Id,
            user.Email,
            new { LockoutMinutes = (int)step.Duration.TotalMinutes, LockoutCount = step.Count });
        return new LockoutNotice(user.Email, user.TimeZone, now, request.ClientIp, request.UserAgent);
    }

    /// <summary>Resets both counters after a completed sign-in (all factors passed).</summary>
    /// <param name="user">User.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task.</returns>
    public Task RecordSignInAsync(UserAccount user, CancellationToken cancellationToken) => ClearAsync(user, cancellationToken);

    /// <summary>Clears any lockout after a successful password reset.</summary>
    /// <param name="user">User.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task.</returns>
    public Task ClearAfterResetAsync(UserAccount user, CancellationToken cancellationToken) => ClearAsync(user, cancellationToken);

    /// <summary>Breaks the run of consecutive failures without touching the escalation history.</summary>
    /// <param name="user">User.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task.</returns>
    public Task ResetFailureCountAsync(UserAccount user, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(user);
        return accounts.SetLockoutAsync(
            user.Id,
            new LockoutState(0, user.LockoutEnd, user.LockoutCount, user.LastLockoutAt),
            cancellationToken);
    }

    private async Task ClearAsync(UserAccount user, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(user);
        await accounts.SetLockoutAsync(user.Id, new LockoutState(0, null, 0, user.LastLockoutAt), cancellationToken);
        if (user.LockoutEnd is not null)
        {
            audit.Note(AuditEventType.LockoutCleared, user.Id);
        }
    }
}
