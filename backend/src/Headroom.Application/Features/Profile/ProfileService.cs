// SECURITY-CRITICAL: requires independent review
// Profile, password change and "sign out everywhere" (CON-001 §2.1, CON-002 §2). The user ID always comes from
// ICurrentUser, never from the request.
using Headroom.Application.Abstractions;
using Headroom.Application.Exceptions;
using Headroom.Application.Features.Auth;
using Headroom.Application.Features.Security;
using Headroom.Domain.Common;

namespace Headroom.Application.Features.Profile;

/// <summary>The signed-in user's own account operations.</summary>
public sealed class ProfileService(
    IAppDbContext db,
    IUserAccounts accounts,
    ISessionManager sessions,
    IPwnedPasswordChecker pwned,
    IAccountMailer mailer,
    LockoutGuard lockout,
    AuditLog audit,
    ICurrentUser currentUser,
    MeReader me)
{
    private Guid UserId => currentUser.UserId
        ?? throw new InvalidOperationException("Profile operations need a signed-in user.");

    /// <summary>The signed-in user.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The user.</returns>
    public Task<MeDto> GetAsync(CancellationToken cancellationToken) => me.ReadAsync(UserId, cancellationToken);

    /// <summary>Changes display name and/or time zone.</summary>
    /// <param name="request">Validated changes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The updated user.</returns>
    public async Task<MeDto> UpdateAsync(UpdateMeRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        await accounts.UpdateProfileAsync(UserId, request.DisplayName?.Trim(), request.TimeZone, cancellationToken);
        return await me.ReadAsync(UserId, cancellationToken);
    }

    /// <summary>Changes the password; other sessions are revoked and this one is re-issued.</summary>
    /// <param name="request">Validated request.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task.</returns>
    /// <exception cref="InvalidCredentialsException">Wrong current password, or locked out.</exception>
    public async Task ChangePasswordAsync(ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        await pwned.EnsureNotBreachedAsync(request.NewPassword, "newPassword", cancellationToken);

        var (changed, notice) = await accounts.ExecuteLockedAsync<(bool, LockoutNotice?)>(
            UserId,
            async user =>
            {
                if (lockout.IsLocked(user))
                {
                    audit.Failure(AuditEventType.PasswordChanged, user.Id, AuditFailureReason.LockedOut);
                    return (false, null);
                }

                if (!await accounts.CheckPasswordAsync(user.Id, request.CurrentPassword, cancellationToken))
                {
                    audit.Failure(AuditEventType.PasswordChanged, user.Id, AuditFailureReason.BadPassword);
                    return (false, await lockout.RecordFailureAsync(user, cancellationToken));
                }

                await lockout.ResetFailureCountAsync(user, cancellationToken);
                await accounts.ChangePasswordAsync(user.Id, request.CurrentPassword, request.NewPassword, cancellationToken);
                audit.Success(AuditEventType.PasswordChanged, user.Id, detail: new { Via = "change" });
                return (true, null);
            },
            cancellationToken);

        if (notice is not null)
        {
            mailer.QueueLockoutNotice(notice);
        }

        if (!changed)
        {
            throw new InvalidCredentialsException("The current password is incorrect.");
        }

        await sessions.RefreshAsync(UserId, cancellationToken);
    }

    /// <summary>Revokes every session, including this one.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task.</returns>
    public async Task RevokeAllSessionsAsync(CancellationToken cancellationToken)
    {
        await accounts.RevokeSessionsAsync(UserId, cancellationToken);
        audit.Success(AuditEventType.Logout, UserId, detail: new { Scope = "all_sessions" });
        await db.SaveChangesAsync(cancellationToken);
        await sessions.SignOutAsync();
    }
}
