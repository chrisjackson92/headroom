using Headroom.Domain.Common;

namespace Headroom.Domain.Entities;

/// <summary>A savings goal (BLU-002 §3.14).</summary>
public sealed class SavingsGoal : IUserOwned, IHasTimestamps
{
    /// <summary>UUID v7 primary key.</summary>
    public Guid Id { get; set; }

    /// <inheritdoc />
    public Guid UserId { get; set; }

    /// <summary>Display name, at most 80 characters.</summary>
    public required string Name { get; set; }

    /// <summary>Amount to reach.</summary>
    public decimal TargetAmount { get; set; }

    /// <summary>Deadline; when <c>null</c> a planned contribution is required.</summary>
    public DateOnly? TargetDate { get; set; }

    /// <summary>How progress is measured.</summary>
    public GoalProgressMode ProgressMode { get; set; }

    /// <summary>Required for <see cref="GoalProgressMode.AccountBalance"/>.</summary>
    public Guid? LinkedAccountId { get; set; }

    /// <summary>Balance already present at creation, which does not count toward the goal.</summary>
    public decimal BaselineAmount { get; set; }

    /// <summary>Planned monthly contribution; <c>null</c> = computed automatically.</summary>
    public decimal? PlannedMonthlyContribution { get; set; }

    /// <summary>Goal state.</summary>
    public GoalStatus Status { get; set; } = GoalStatus.Active;

    /// <summary>Created by the wizard as the emergency fund (BLU-005 §5).</summary>
    public bool IsEmergencyFund { get; set; }

    /// <inheritdoc />
    public DateTimeOffset CreatedAt { get; set; }

    /// <inheritdoc />
    public DateTimeOffset UpdatedAt { get; set; }
}
