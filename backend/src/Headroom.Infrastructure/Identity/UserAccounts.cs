// SECURITY-CRITICAL: requires independent review
// IUserAccounts over ASP.NET Core Identity. Lockout decisions are NOT made here (UserManager's own lockout checks
// read the system clock and use a fixed duration; CON-001 §2.4 replaces both). `users` is not user-filtered, so no
// query filter is bypassed.
using System.Buffers.Text;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Headroom.Application.Abstractions;
using Headroom.Application.Exceptions;
using Headroom.Infrastructure.Persistence;
using Headroom.Infrastructure.Persistence.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Headroom.Infrastructure.Identity;

/// <summary>Identity-backed account storage.</summary>
public sealed class UserAccounts(UserManager<User> users, AppDbContext db, TimeProvider time) : IUserAccounts
{
    private const string TokenProvider = "[Headroom]";
    private const string LastTotpCode = "LastTotpCode";
    private const int RecoveryCodeCount = 10;

    // Identity accepts a code for at most two 30-second steps either side of its own.
    private static readonly TimeSpan ReplayWindow = TimeSpan.FromMinutes(3);

    /// <inheritdoc />
    public async Task<UserAccount?> FindByEmailAsync(string email, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var user = await users.FindByEmailAsync(email);
        return user is null ? null : await SnapshotAsync(user);
    }

    /// <inheritdoc />
    public async Task<UserAccount?> FindByIdAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await db.Users.FindAsync([userId], cancellationToken);
        return user is null ? null : await SnapshotAsync(user);
    }

    /// <inheritdoc />
    public async Task<T> ExecuteLockedAsync<T>(Guid userId, Func<UserAccount, Task<T>> work, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(work);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.Database.ExecuteSqlAsync($"SELECT 1 FROM users WHERE id = {userId} FOR UPDATE", cancellationToken);

        var user = await RequireAsync(userId, cancellationToken);
        await db.Entry(user).ReloadAsync(cancellationToken);
        var result = await work(await SnapshotAsync(user));

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    /// <inheritdoc />
    public async Task<Guid?> CreateAsync(
        string email, string password, string displayName, string timeZone, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var user = new User { UserName = email, Email = email, DisplayName = displayName, TimeZone = timeZone };
        try
        {
            var result = await users.CreateAsync(user, password);
            if (result.Succeeded)
            {
                return user.Id;
            }

            if (result.Errors.All(IsDuplicate))
            {
                db.Entry(user).State = EntityState.Detached;
                return null;
            }

            throw Invalid("password", result);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Lost a race with a concurrent registration of the same address.
            db.Entry(user).State = EntityState.Detached;
            return null;
        }
    }

    /// <inheritdoc />
    public async Task<bool> CheckPasswordAsync(Guid userId, string password, CancellationToken cancellationToken) =>
        await users.CheckPasswordAsync(await RequireAsync(userId, cancellationToken), password);

    /// <inheritdoc />
    public void SimulatePasswordWork(string password) =>
        users.PasswordHasher.HashPassword(new User { DisplayName = string.Empty }, password);

    /// <inheritdoc />
    public async Task SetLockoutAsync(Guid userId, LockoutState state, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(state);
        var user = await RequireAsync(userId, cancellationToken);
        user.AccessFailedCount = state.AccessFailedCount;
        user.LockoutCount = state.LockoutCount;
        user.LastLockoutAt = state.LastLockoutAt;
        user.LockoutEnabled = true;

        // CON-001 §2.4 names SetLockoutEndDateAsync; it also persists the columns set above.
        Ensure(await users.SetLockoutEndDateAsync(user, state.LockoutEnd));
    }

    /// <inheritdoc />
    public async Task<string> CreateEmailConfirmationTokenAsync(Guid userId, CancellationToken cancellationToken) =>
        Encode(await users.GenerateEmailConfirmationTokenAsync(await RequireAsync(userId, cancellationToken)));

    /// <inheritdoc />
    public async Task<bool> ConfirmEmailAsync(Guid userId, string token, CancellationToken cancellationToken)
    {
        var user = await RequireAsync(userId, cancellationToken);
        return Decode(token) is { } decoded && (await users.ConfirmEmailAsync(user, decoded)).Succeeded;
    }

    /// <inheritdoc />
    public async Task<string> CreatePasswordResetTokenAsync(Guid userId, CancellationToken cancellationToken) =>
        Encode(await users.GeneratePasswordResetTokenAsync(await RequireAsync(userId, cancellationToken)));

    /// <inheritdoc />
    public async Task<bool> ResetPasswordAsync(Guid userId, string token, string newPassword, CancellationToken cancellationToken)
    {
        var user = await RequireAsync(userId, cancellationToken);
        if (Decode(token) is not { } decoded)
        {
            return false;
        }

        var result = await users.ResetPasswordAsync(user, decoded, newPassword);
        if (result.Succeeded)
        {
            return true;
        }

        return result.Errors.Any(e => e.Code == nameof(IdentityErrorDescriber.InvalidToken))
            ? false
            : throw Invalid("newPassword", result);
    }

    /// <inheritdoc />
    public async Task ChangePasswordAsync(
        Guid userId, string currentPassword, string newPassword, CancellationToken cancellationToken)
    {
        var user = await RequireAsync(userId, cancellationToken);
        var result = await users.ChangePasswordAsync(user, currentPassword, newPassword);
        if (!result.Succeeded)
        {
            throw Invalid("newPassword", result);
        }
    }

    /// <inheritdoc />
    public async Task UpdateProfileAsync(Guid userId, string? displayName, string? timeZone, CancellationToken cancellationToken)
    {
        var user = await RequireAsync(userId, cancellationToken);
        user.DisplayName = displayName ?? user.DisplayName;
        user.TimeZone = timeZone ?? user.TimeZone;
        Ensure(await users.UpdateAsync(user));
    }

    /// <inheritdoc />
    public async Task RevokeSessionsAsync(Guid userId, CancellationToken cancellationToken) =>
        Ensure(await users.UpdateSecurityStampAsync(await RequireAsync(userId, cancellationToken)));

    /// <inheritdoc />
    public async Task<string> GetOrCreateAuthenticatorKeyAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await RequireAsync(userId, cancellationToken);
        var key = await users.GetAuthenticatorKeyAsync(user);
        if (key is null)
        {
            Ensure(await users.ResetAuthenticatorKeyAsync(user));
            key = await users.GetAuthenticatorKeyAsync(user);
        }

        return key ?? throw new InvalidOperationException("Identity did not store an authenticator key.");
    }

    /// <inheritdoc />
    public async Task<bool> VerifyTotpAsync(Guid userId, string code, CancellationToken cancellationToken)
    {
        // Identity's authenticator (CON-001 §2.3). It accepts ±2 steps, not the contract's ±1 (EVO-006 item 3, pending);
        // lockout on failed second factors is what bounds the wider window.
        var user = await RequireAsync(userId, cancellationToken);
        var normalized = code.Replace(" ", string.Empty, StringComparison.Ordinal);
        if (!await users.VerifyTwoFactorTokenAsync(user, users.Options.Tokens.AuthenticatorTokenProvider, normalized))
        {
            return false;
        }

        // RFC 6238 §5.2: an accepted code is not accepted again while it could still verify.
        var digest = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{user.Id:N}:{normalized}")));
        var now = time.GetUtcNow();
        if (await users.GetAuthenticationTokenAsync(user, TokenProvider, LastTotpCode) is { } last
            && last.Split(':') is [var usedDigest, var usedAt]
            && usedDigest == digest
            && now - DateTimeOffset.FromUnixTimeSeconds(long.Parse(usedAt, CultureInfo.InvariantCulture)) < ReplayWindow)
        {
            return false;
        }

        Ensure(await users.SetAuthenticationTokenAsync(
            user, TokenProvider, LastTotpCode, string.Create(CultureInfo.InvariantCulture, $"{digest}:{now.ToUnixTimeSeconds()}")));
        return true;
    }

    /// <inheritdoc />
    public async Task EnableMfaAsync(Guid userId, CancellationToken cancellationToken) =>
        Ensure(await users.SetTwoFactorEnabledAsync(await RequireAsync(userId, cancellationToken), true));

    /// <inheritdoc />
    public async Task DeleteAsync(Guid userId, CancellationToken cancellationToken) =>
        Ensure(await users.DeleteAsync(await RequireAsync(userId, cancellationToken)));

    /// <inheritdoc />
    public async Task DisableMfaAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await RequireAsync(userId, cancellationToken);
        Ensure(await users.SetTwoFactorEnabledAsync(user, false));
        Ensure(await users.ResetAuthenticatorKeyAsync(user)); // the removed authenticator stops working
        await users.GenerateNewTwoFactorRecoveryCodesAsync(user, 0); // discards the old codes
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> GenerateRecoveryCodesAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await RequireAsync(userId, cancellationToken);
        var codes = await users.GenerateNewTwoFactorRecoveryCodesAsync(user, RecoveryCodeCount);
        return codes?.ToList() ?? throw new InvalidOperationException("Identity did not generate recovery codes.");
    }

    /// <inheritdoc />
    public async Task<bool> RedeemRecoveryCodeAsync(Guid userId, string recoveryCode, CancellationToken cancellationToken)
    {
        var user = await RequireAsync(userId, cancellationToken);
        return (await users.RedeemTwoFactorRecoveryCodeAsync(user, recoveryCode)).Succeeded;
    }

    /// <inheritdoc />
    public async Task<int> CountRecoveryCodesAsync(Guid userId, CancellationToken cancellationToken) =>
        await users.CountRecoveryCodesAsync(await RequireAsync(userId, cancellationToken));

    private static bool IsDuplicate(IdentityError error) =>
        error.Code is nameof(IdentityErrorDescriber.DuplicateEmail) or nameof(IdentityErrorDescriber.DuplicateUserName);

    private static string Encode(string token) => Base64Url.EncodeToString(Encoding.UTF8.GetBytes(token));

    private static string? Decode(string token) =>
        Base64Url.IsValid(token) ? Encoding.UTF8.GetString(Base64Url.DecodeFromChars(token)) : null;

    private static DomainValidationException Invalid(string field, IdentityResult result) =>
        new(new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            [field] = result.Errors.Select(e => e.Description).ToArray(),
        });

    private static void Ensure(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            // Codes only: descriptions can contain the email address.
            throw new InvalidOperationException(
                $"Identity update failed: {string.Join(", ", result.Errors.Select(e => e.Code))}.");
        }
    }

    private async Task<User> RequireAsync(Guid userId, CancellationToken cancellationToken) =>
        await db.Users.FindAsync([userId], cancellationToken)
        ?? throw new NotFoundException("The account was not found.");

    private async Task<UserAccount> SnapshotAsync(User user) => new()
    {
        Id = user.Id,
        Email = user.Email ?? string.Empty,
        DisplayName = user.DisplayName,
        TimeZone = user.TimeZone,
        SecurityStamp = user.SecurityStamp ?? string.Empty,
        IsDemo = user.IsDemo,
        IsAdmin = await users.IsInRoleAsync(user, Role.Admin),
        EmailConfirmed = user.EmailConfirmed,
        MfaEnabled = user.TwoFactorEnabled,
        RealLinkingEnabled = user.RealLinkingEnabled,
        AccessFailedCount = user.AccessFailedCount,
        LockoutEnd = user.LockoutEnd,
        LockoutCount = user.LockoutCount,
        LastLockoutAt = user.LastLockoutAt,
    };
}
