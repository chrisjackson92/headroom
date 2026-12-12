// SECURITY-CRITICAL: requires independent review
// The port over ASP.NET Core Identity. Application services decide (lockout, audit, what the client learns);
// the implementation only stores, hashes and verifies.
namespace Headroom.Application.Abstractions;

/// <summary>A snapshot of a <c>users</c> row, without secrets other than the revocation stamp.</summary>
public sealed record UserAccount
{
    /// <summary>User ID.</summary>
    public required Guid Id { get; init; }

    /// <summary>Email address.</summary>
    public required string Email { get; init; }

    /// <summary>Display name.</summary>
    public required string DisplayName { get; init; }

    /// <summary>IANA time zone ID.</summary>
    public required string TimeZone { get; init; }

    /// <summary>Identity security stamp; changes revoke sessions. Never returned or logged.</summary>
    public required string SecurityStamp { get; init; }

    /// <summary>The shared demo user.</summary>
    public bool IsDemo { get; init; }

    /// <summary>Has the <c>admin</c> role.</summary>
    public bool IsAdmin { get; init; }

    /// <summary>Email confirmed.</summary>
    public bool EmailConfirmed { get; init; }

    /// <summary>TOTP enabled.</summary>
    public bool MfaEnabled { get; init; }

    /// <summary>Allowlisted for production providers.</summary>
    public bool RealLinkingEnabled { get; init; }

    /// <summary>Consecutive failed attempts.</summary>
    public int AccessFailedCount { get; init; }

    /// <summary>End of the current or last lockout.</summary>
    public DateTimeOffset? LockoutEnd { get; init; }

    /// <summary>Lockouts within the escalation window.</summary>
    public short LockoutCount { get; init; }

    /// <summary>When the last lockout started.</summary>
    public DateTimeOffset? LastLockoutAt { get; init; }
}

/// <summary>The lockout columns of a user (BLU-002 §3.1).</summary>
/// <param name="AccessFailedCount">Consecutive failed attempts.</param>
/// <param name="LockoutEnd">Locked until this instant.</param>
/// <param name="LockoutCount">Lockouts within the escalation window.</param>
/// <param name="LastLockoutAt">When the last lockout started.</param>
public sealed record LockoutState(int AccessFailedCount, DateTimeOffset? LockoutEnd, short LockoutCount, DateTimeOffset? LastLockoutAt);

/// <summary>Account storage and credential verification.</summary>
public interface IUserAccounts
{
    /// <summary>Finds a user by email (case-insensitive).</summary>
    /// <param name="email">Email.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The user, or <c>null</c>.</returns>
    Task<UserAccount?> FindByEmailAsync(string email, CancellationToken cancellationToken);

    /// <summary>Finds a user by ID.</summary>
    /// <param name="userId">User ID.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The user, or <c>null</c>.</returns>
    Task<UserAccount?> FindByIdAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>
    /// Runs <paramref name="work"/> in a transaction holding a row lock on the user, so concurrent credential
    /// attempts are evaluated one at a time and no failure count is lost. Pending changes are saved and committed
    /// when the work returns; a thrown exception rolls everything back.
    /// </summary>
    /// <typeparam name="T">Result type.</typeparam>
    /// <param name="userId">User to lock.</param>
    /// <param name="work">Work; receives the user as read under the lock.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The result of the work.</returns>
    Task<T> ExecuteLockedAsync<T>(Guid userId, Func<UserAccount, Task<T>> work, CancellationToken cancellationToken);

    /// <summary>Creates an unconfirmed user with a hashed password.</summary>
    /// <param name="email">Email.</param>
    /// <param name="password">Password.</param>
    /// <param name="displayName">Display name.</param>
    /// <param name="timeZone">IANA time zone.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The new user ID, or <c>null</c> when the email is already taken.</returns>
    Task<Guid?> CreateAsync(string email, string password, string displayName, string timeZone, CancellationToken cancellationToken);

    /// <summary>Verifies a password.</summary>
    /// <param name="userId">User.</param>
    /// <param name="password">Candidate.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Whether it matches.</returns>
    Task<bool> CheckPasswordAsync(Guid userId, string password, CancellationToken cancellationToken);

    /// <summary>Spends the time of a password hash when there is no user to verify against (timing equality).</summary>
    /// <param name="password">Submitted password.</param>
    void SimulatePasswordWork(string password);

    /// <summary>Writes the lockout columns.</summary>
    /// <param name="userId">User.</param>
    /// <param name="state">New values.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task.</returns>
    Task SetLockoutAsync(Guid userId, LockoutState state, CancellationToken cancellationToken);

    /// <summary>Creates a URL-safe email confirmation token.</summary>
    /// <param name="userId">User.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The token.</returns>
    Task<string> CreateEmailConfirmationTokenAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Confirms the email if the token is valid.</summary>
    /// <param name="userId">User.</param>
    /// <param name="token">Token from the link.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Whether the email was confirmed.</returns>
    Task<bool> ConfirmEmailAsync(Guid userId, string token, CancellationToken cancellationToken);

    /// <summary>Creates a URL-safe, time-limited, single-use password reset token.</summary>
    /// <param name="userId">User.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The token.</returns>
    Task<string> CreatePasswordResetTokenAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Sets a new password if the token is valid, rotating the security stamp.</summary>
    /// <param name="userId">User.</param>
    /// <param name="token">Token from the link.</param>
    /// <param name="newPassword">New password.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns><c>false</c> when the token is invalid, used or expired.</returns>
    Task<bool> ResetPasswordAsync(Guid userId, string token, string newPassword, CancellationToken cancellationToken);

    /// <summary>Replaces the password (the current one is already verified), rotating the security stamp.</summary>
    /// <param name="userId">User.</param>
    /// <param name="currentPassword">Current password.</param>
    /// <param name="newPassword">New password.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task.</returns>
    Task ChangePasswordAsync(Guid userId, string currentPassword, string newPassword, CancellationToken cancellationToken);

    /// <summary>Changes display name and/or time zone; <c>null</c> leaves a value unchanged.</summary>
    /// <param name="userId">User.</param>
    /// <param name="displayName">New display name.</param>
    /// <param name="timeZone">New time zone.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task.</returns>
    Task UpdateProfileAsync(Guid userId, string? displayName, string? timeZone, CancellationToken cancellationToken);

    /// <summary>Rotates the security stamp, which revokes every session.</summary>
    /// <param name="userId">User.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task.</returns>
    Task RevokeSessionsAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Returns the pending authenticator key, creating one if there is none.</summary>
    /// <param name="userId">User.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Base32 key.</returns>
    Task<string> GetOrCreateAuthenticatorKeyAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Verifies a TOTP code (30 s step) and consumes it, so it cannot be replayed.</summary>
    /// <param name="userId">User.</param>
    /// <param name="code">Six digits.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Whether the code is valid and unused.</returns>
    Task<bool> VerifyTotpAsync(Guid userId, string code, CancellationToken cancellationToken);

    /// <summary>Turns two-factor sign-in on.</summary>
    /// <param name="userId">User.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task.</returns>
    Task EnableMfaAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>
    /// Deletes the user. Every user-owned table cascades in the database; <c>audit_events</c> keeps its rows with the
    /// user set to null. The caller has already verified the password and revoked provider credentials.
    /// </summary>
    /// <param name="userId">User.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task.</returns>
    Task DeleteAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Turns two-factor sign-in off and discards the key and recovery codes.</summary>
    /// <param name="userId">User.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task.</returns>
    Task DisableMfaAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Replaces the recovery codes. Only hashes are stored.</summary>
    /// <param name="userId">User.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The new codes, to show once.</returns>
    Task<IReadOnlyList<string>> GenerateRecoveryCodesAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Consumes a recovery code.</summary>
    /// <param name="userId">User.</param>
    /// <param name="recoveryCode">Candidate.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Whether it was valid and unused.</returns>
    Task<bool> RedeemRecoveryCodeAsync(Guid userId, string recoveryCode, CancellationToken cancellationToken);

    /// <summary>Number of unused recovery codes.</summary>
    /// <param name="userId">User.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The count.</returns>
    Task<int> CountRecoveryCodesAsync(Guid userId, CancellationToken cancellationToken);
}
