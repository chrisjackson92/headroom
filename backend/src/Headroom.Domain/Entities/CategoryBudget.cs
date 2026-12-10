using Headroom.Domain.Common;

namespace Headroom.Domain.Entities;

/// <summary>Planned amount for one category in one budget month (BLU-002 §3.12).</summary>
public sealed class CategoryBudget : IUserOwned, IHasTimestamps
{
    /// <summary>UUID v7 primary key.</summary>
    public Guid Id { get; set; }

    /// <inheritdoc />
    public Guid UserId { get; set; }

    /// <summary>Budget month.</summary>
    public Guid BudgetMonthId { get; set; }

    /// <summary>Leaf category of kind fixed, flexible or sinking.</summary>
    public Guid CategoryId { get; set; }

    /// <summary>Limit, plan or contribution; never negative.</summary>
    public decimal PlannedAmount { get; set; }

    /// <summary>Rollover behavior.</summary>
    public RolloverMode RolloverMode { get; set; } = RolloverMode.None;

    /// <summary>Carry from the prior month, written when it closes (BLU-005 §3).</summary>
    public decimal CarryIn { get; set; }

    /// <inheritdoc />
    public DateTimeOffset CreatedAt { get; set; }

    /// <inheritdoc />
    public DateTimeOffset UpdatedAt { get; set; }
}
