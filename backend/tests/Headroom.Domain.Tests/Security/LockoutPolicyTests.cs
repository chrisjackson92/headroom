// SECURITY-CRITICAL: requires independent review
using FsCheck;
using FsCheck.Xunit;
using Headroom.Domain.Security;

namespace Headroom.Domain.Tests.Security;

/// <summary>The progressive lockout arithmetic of CON-001 §2.4.</summary>
public sealed class LockoutPolicyTests
{
    private static readonly DateTimeOffset Now = new(2026, 6, 1, 12, 0, 0, TimeSpan.Zero);

    /// <summary>The ladder is 15 min, 30 min, 1 h, then 24 h for every further lockout.</summary>
    /// <param name="previous">Previous count.</param>
    /// <param name="count">Expected new count.</param>
    /// <param name="minutes">Expected duration in minutes.</param>
    [Theory]
    [InlineData(0, 1, 15)]
    [InlineData(1, 2, 30)]
    [InlineData(2, 3, 60)]
    [InlineData(3, 4, 1440)]
    [InlineData(4, 5, 1440)]
    [InlineData(40, 41, 1440)]
    public void LadderWithinTheWindow(short previous, short count, int minutes)
    {
        var step = LockoutPolicy.Next(previous, Now.AddHours(-1), Now);

        step.Count.ShouldBe(count);
        step.Duration.ShouldBe(TimeSpan.FromMinutes(minutes));
    }

    /// <summary>A first lockout, or one more than 24 hours after the last, starts the ladder again.</summary>
    [Fact]
    public void StartsOverWhenThereIsNoRecentLockout()
    {
        LockoutPolicy.Next(3, null, Now).Count.ShouldBe((short)1);
        LockoutPolicy.Next(3, Now - LockoutPolicy.EscalationWindow - TimeSpan.FromSeconds(1), Now).Count.ShouldBe((short)1);
        LockoutPolicy.Next(3, Now - LockoutPolicy.EscalationWindow, Now).Count.ShouldBe((short)4, "exactly 24 hours still escalates");
    }

    /// <summary>The count never exceeds the column type.</summary>
    [Fact]
    public void CountSaturates() => LockoutPolicy.Next(short.MaxValue, Now, Now).Count.ShouldBe(short.MaxValue);

    /// <summary>A negative count is a caller bug.</summary>
    [Fact]
    public void NegativeCountIsRejected() => Should.Throw<ArgumentOutOfRangeException>(() => LockoutPolicy.Next(-1, null, Now));

    /// <summary>For any history the duration is one of the four steps and never more than 24 hours.</summary>
    /// <param name="previous">Previous count.</param>
    /// <param name="ageMinutes">Minutes since the last lockout.</param>
    /// <returns>The property.</returns>
    [Property]
    public bool DurationIsAlwaysOneOfTheLadderSteps(NonNegativeInt previous, NonNegativeInt ageMinutes)
    {
        var step = LockoutPolicy.Next((short)(previous.Get % short.MaxValue), Now.AddMinutes(-ageMinutes.Get), Now);
        TimeSpan[] allowed = [TimeSpan.FromMinutes(15), TimeSpan.FromMinutes(30), TimeSpan.FromHours(1), TimeSpan.FromHours(24)];
        return allowed.Contains(step.Duration) && step.Duration <= TimeSpan.FromHours(24) && step.Count >= 1;
    }

    /// <summary>Inside the window the count rises by exactly one and durations never shrink.</summary>
    /// <param name="previous">Previous count.</param>
    /// <returns>The property.</returns>
    [Property]
    public bool EscalationIsMonotonic(NonNegativeInt previous)
    {
        var count = (short)(previous.Get % 1000);
        var first = LockoutPolicy.Next(count, Now, Now);
        var second = LockoutPolicy.Next(first.Count, Now, Now);
        return first.Count == count + 1 && second.Count == first.Count + 1 && second.Duration >= first.Duration;
    }

    /// <summary>Outside the window the result does not depend on how long ago or how many.</summary>
    /// <param name="previous">Previous count.</param>
    /// <param name="extraMinutes">Minutes beyond the window.</param>
    /// <returns>The property.</returns>
    [Property]
    public bool OutsideTheWindowAlwaysRestarts(NonNegativeInt previous, PositiveInt extraMinutes)
    {
        var last = Now - LockoutPolicy.EscalationWindow - TimeSpan.FromMinutes(extraMinutes.Get);
        var step = LockoutPolicy.Next((short)(previous.Get % short.MaxValue), last, Now);
        return step.Count == 1 && step.Duration == TimeSpan.FromMinutes(15);
    }
}
