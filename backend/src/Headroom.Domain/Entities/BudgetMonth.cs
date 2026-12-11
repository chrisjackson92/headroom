using Headroom.Domain.Common;

namespace Headroom.Domain.Entities;

/// <summary>A user's budget for one calendar month (BLU-002 §3.11).</summary>
public sealed class BudgetMonth : IUserOwned, IHasTimestamps
{
    /// <summary>UUID v7 primary key.</summary>
    public Guid Id { get; set; }

    /// <inheritdoc />
    public Guid UserId { get; set; }

    /// <summary>First day of the month.</summary>
    public DateOnly Month { get; set; }

    /// <summary>Open or closed.</summary>
    public BudgetMonthStatus Status { get; set; } = BudgetMonthStatus.Open;

    /// <summary>Per-month manual income override (BLU-005 §2.1).</summary>
    public decimal? ExpectedIncomeOverride { get; set; }

    /// <summary>Set by the <c>close-months</c> job.</summary>
    public DateTimeOffset? ClosedAt { get; set; }

    /// <inheritdoc />
    public DateTimeOffset CreatedAt { get; set; }

    /// <inheritdoc />
    public DateTimeOffset UpdatedAt { get; set; }
}
