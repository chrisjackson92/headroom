// SECURITY-CRITICAL: requires independent review
using System.Net;

namespace Headroom.Application.Abstractions;

/// <summary>The user who passed the password step and still owes a second factor.</summary>
/// <param name="UserId">User.</param>
/// <param name="SecurityStamp">Stamp at the password step; a change since then voids the pending sign-in.</param>
public sealed record PendingMfa(Guid UserId, string SecurityStamp);

/// <summary>Issues and ends the browser session (CON-001 §2.1, §2.3).</summary>
public interface ISessionManager
{
    /// <summary>Issues a new session.</summary>
    /// <param name="userId">User.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task.</returns>
    Task SignInAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Starts the five-minute second-factor window.</summary>
    /// <param name="user">User who passed the password step.</param>
    /// <returns>A task.</returns>
    Task BeginMfaAsync(UserAccount user);

    /// <summary>Reads the pending second-factor sign-in.</summary>
    /// <returns>The pending sign-in, or <c>null</c> when there is none or it expired.</returns>
    Task<PendingMfa?> GetPendingMfaAsync();

    /// <summary>Ends the current session.</summary>
    /// <returns>A task.</returns>
    Task SignOutAsync();

    /// <summary>Re-issues the current session after a security change, keeping its original sign-in time.</summary>
    /// <param name="userId">Signed-in user.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task.</returns>
    Task RefreshAsync(Guid userId, CancellationToken cancellationToken);
}

/// <summary>Client facts recorded with audit events (CON-001 §2.6).</summary>
public interface IRequestMetadata
{
    /// <summary>Client IP after trusted forwarded headers only.</summary>
    IPAddress? ClientIp { get; }

    /// <summary>User agent header, if any.</summary>
    string? UserAgent { get; }
}
