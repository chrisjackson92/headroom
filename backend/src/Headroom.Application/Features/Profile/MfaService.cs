// SECURITY-CRITICAL: requires independent review
// TOTP enrollment and removal (CON-001 §2.3, CON-002 §2). Reading guide: setup never reveals the key of an
// enrolled authenticator; disable needs password AND code; wrong credentials on an enrolled account count toward
// lockout. Security-stamp changes made by Identity revoke other sessions; the current one is re-issued.
using Headroom.Application.Abstractions;
using Headroom.Application.Exceptions;
using Headroom.Application.Features.Security;
using Headroom.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Headroom.Application.Features.Profile;

/// <summary>Two-factor management for the signed-in user.</summary>
public sealed class MfaService(
    IAppDbContext db,
    IUserAccounts accounts,
    ISessionManager sessions,
    IAccountMailer mailer,
    LockoutGuard lockout,
    AuditLog audit,
    ICurrentUser currentUser)
{
    private const string Issuer = "Headroom";
    private const string WrongCode = "The code is incorrect.";
    private const string CodeField = "code";

    private enum DisableVerdict
    {
        Rejected,
        ProductionConnections,
        Disabled,
    }

    private Guid UserId => currentUser.UserId
        ?? throw new InvalidOperationException("MFA operations need a signed-in user.");

    /// <summary>Enrollment status.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Status.</returns>
    public async Task<MfaStatusDto> GetStatusAsync(CancellationToken cancellationToken)
    {
        var user = await RequireUserAsync(cancellationToken);
        var remaining = user.MfaEnabled ? await accounts.CountRecoveryCodesAsync(user.Id, cancellationToken) : 0;
        return new MfaStatusDto(user.MfaEnabled, remaining);
    }

    /// <summary>Returns the key to put into an authenticator app.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Shared key and <c>otpauth://</c> URI.</returns>
    /// <exception cref="ConflictException">Already enrolled.</exception>
    public async Task<MfaSetupDto> SetupAsync(CancellationToken cancellationToken)
    {
        var user = await RequireUserAsync(cancellationToken);
        if (user.MfaEnabled)
        {
            throw new ConflictException("Two-factor authentication is already on. Turn it off to enroll again.");
        }

        var key = await accounts.GetOrCreateAuthenticatorKeyAsync(user.Id, cancellationToken);
        await sessions.RefreshAsync(user.Id, cancellationToken);
        var uri = $"otpauth://totp/{Issuer}:{Uri.EscapeDataString(user.Email)}?secret={key}&issuer={Issuer}&digits=6&period=30";
        return new MfaSetupDto(key, uri);
    }

    /// <summary>Turns MFA on after proving the authenticator works.</summary>
    /// <param name="request">Code.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Recovery codes, shown once.</returns>
    /// <exception cref="DomainValidationException">Wrong code, or already enrolled.</exception>
    public async Task<RecoveryCodesDto> EnableAsync(MfaCodeRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var user = await RequireUserAsync(cancellationToken);
        if (user.MfaEnabled)
        {
            throw DomainValidationException.ForField(CodeField, "Two-factor authentication is already on.");
        }

        if (!await accounts.VerifyTotpAsync(user.Id, request.Code, cancellationToken))
        {
            audit.Failure(AuditEventType.MfaChallenge, user.Id, AuditFailureReason.MfaFailed);
            await db.SaveChangesAsync(cancellationToken);
            throw DomainValidationException.ForField(CodeField, WrongCode);
        }

        await accounts.EnableMfaAsync(user.Id, cancellationToken);
        var codes = await accounts.GenerateRecoveryCodesAsync(user.Id, cancellationToken);
        audit.Success(AuditEventType.MfaChallenge, user.Id);
        audit.Success(AuditEventType.MfaEnabled, user.Id);
        await db.SaveChangesAsync(cancellationToken);
        await sessions.RefreshAsync(user.Id, cancellationToken);
        return new RecoveryCodesDto(codes);
    }

    /// <summary>Turns MFA off.</summary>
    /// <param name="request">Password and code.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task.</returns>
    /// <exception cref="InvalidCredentialsException">Wrong password or code, or locked out.</exception>
    /// <exception cref="ConflictException">Production connections exist, or MFA is not on.</exception>
    public async Task DisableAsync(MfaDisableRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!(await RequireUserAsync(cancellationToken)).MfaEnabled)
        {
            throw new ConflictException("Two-factor authentication is not on.");
        }

        var (verdict, notice) = await accounts.ExecuteLockedAsync(
            UserId,
            user => TryDisableAsync(user, request, cancellationToken),
            cancellationToken);

        if (notice is not null)
        {
            mailer.QueueLockoutNotice(notice);
        }

        if (verdict == DisableVerdict.Rejected)
        {
            throw new InvalidCredentialsException("The password or code is incorrect.");
        }

        if (verdict == DisableVerdict.ProductionConnections)
        {
            throw new ConflictException("Remove your production connections before turning off two-factor authentication.");
        }

        await sessions.RefreshAsync(UserId, cancellationToken);
    }

    /// <summary>Replaces the recovery codes.</summary>
    /// <param name="request">Code.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>New codes, shown once.</returns>
    /// <exception cref="DomainValidationException">Wrong code, locked out, or MFA not on.</exception>
    public async Task<RecoveryCodesDto> RegenerateRecoveryCodesAsync(MfaCodeRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var (codes, notice) = await accounts.ExecuteLockedAsync<(IReadOnlyList<string>?, LockoutNotice?)>(
            UserId,
            async user =>
            {
                if (!user.MfaEnabled || lockout.IsLocked(user))
                {
                    return (null, null);
                }

                if (!await accounts.VerifyTotpAsync(user.Id, request.Code, cancellationToken))
                {
                    audit.Failure(AuditEventType.MfaChallenge, user.Id, AuditFailureReason.MfaFailed);
                    return (null, await lockout.RecordFailureAsync(user, cancellationToken));
                }

                await lockout.ResetFailureCountAsync(user, cancellationToken);
                audit.Success(AuditEventType.MfaChallenge, user.Id);
                return (await accounts.GenerateRecoveryCodesAsync(user.Id, cancellationToken), null);
            },
            cancellationToken);

        if (notice is not null)
        {
            mailer.QueueLockoutNotice(notice);
        }

        return codes is null ? throw DomainValidationException.ForField(CodeField, WrongCode) : new RecoveryCodesDto(codes);
    }

    private async Task<(DisableVerdict Verdict, LockoutNotice? Notice)> TryDisableAsync(
        UserAccount user, MfaDisableRequest request, CancellationToken cancellationToken)
    {
        if (lockout.IsLocked(user))
        {
            audit.Failure(AuditEventType.MfaChallenge, user.Id, AuditFailureReason.LockedOut);
            return (DisableVerdict.Rejected, null);
        }

        var valid = await accounts.CheckPasswordAsync(user.Id, request.Password, cancellationToken)
            && await accounts.VerifyTotpAsync(user.Id, request.Code, cancellationToken);
        if (!valid)
        {
            audit.Failure(AuditEventType.MfaChallenge, user.Id, AuditFailureReason.MfaFailed);
            return (DisableVerdict.Rejected, await lockout.RecordFailureAsync(user, cancellationToken));
        }

        await lockout.ResetFailureCountAsync(user, cancellationToken);
        audit.Success(AuditEventType.MfaChallenge, user.Id);
        // CON-002 §2: checked only after the credentials, so the answer tells a stranger nothing.
        if (await db.Connections.AnyAsync(c => c.Environment == ProviderEnvironment.Production, cancellationToken))
        {
            return (DisableVerdict.ProductionConnections, null);
        }

        await accounts.DisableMfaAsync(user.Id, cancellationToken);
        audit.Success(AuditEventType.MfaDisabled, user.Id);
        return (DisableVerdict.Disabled, null);
    }

    private async Task<UserAccount> RequireUserAsync(CancellationToken cancellationToken) =>
        await accounts.FindByIdAsync(UserId, cancellationToken)
        ?? throw new NotFoundException("The account was not found.");
}
