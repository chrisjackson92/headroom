// SECURITY-CRITICAL: requires independent review
// Progressive lockout arithmetic (CON-001 §2.4, Human-approved). Pure: the caller supplies "now".
namespace Headroom.Domain.Security;

/// <summary>The lockout that a threshold breach starts.</summary>
/// <param name="Count">New value of <c>users.lockout_count</c>.</param>
/// <param name="Duration">How long the account stays locked.</param>
public sealed record LockoutStep(short Count, TimeSpan Duration);

/// <summary>Thresholds and durations of the account lockout policy.</summary>
public static class LockoutPolicy
{
    /// <summary>Consecutive failures (password or second factor) that start a lockout.</summary>
    public const int FailureThreshold = 5;

    /// <summary>A lockout escalates when the previous one started within this window.</summary>
    public static readonly TimeSpan EscalationWindow = TimeSpan.FromHours(24);

    private static readonly TimeSpan[] Durations =
    [
        TimeSpan.FromMinutes(15),
        TimeSpan.FromMinutes(30),
        TimeSpan.FromHours(1),
        TimeSpan.FromHours(24),
    ];

    /// <summary>Computes the lockout to start now.</summary>
    /// <param name="previousCount">Current <c>users.lockout_count</c>.</param>
    /// <param name="lastLockoutAt">When the previous lockout started, if ever.</param>
    /// <param name="now">Current instant.</param>
    /// <returns>The new count and duration. The duration is capped at the last entry (24 h).</returns>
    public static LockoutStep Next(short previousCount, DateTimeOffset? lastLockoutAt, DateTimeOffset now)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(previousCount);
        var escalates = lastLockoutAt is { } last && now - last <= EscalationWindow;
        var count = escalates ? (short)Math.Min(previousCount + 1, short.MaxValue) : (short)1;
        var index = Math.Clamp(count - 1, 0, Durations.Length - 1);
        return new LockoutStep(count, Durations[index]);
    }
}
