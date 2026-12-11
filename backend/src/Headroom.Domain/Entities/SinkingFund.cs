using Headroom.Domain.Common;

namespace Headroom.Domain.Entities;

/// <summary>Target and due date for a sinking category (BLU-002 §3.13).</summary>
public sealed class SinkingFund : IUserOwned, IHasTimestamps
{
    /// <summary>UUID v7 primary key.</summary>
    public Guid Id { get; set; }

    /// <inheritdoc />
    public Guid UserId { get; set; }

    /// <summary>The sinking category; one fund per category.</summary>
    public Guid CategoryId { get; set; }

    /// <summary>Amount to accumulate.</summary>
    public decimal TargetAmount { get; set; }

    /// <summary>When the money is needed.</summary>
    public DateOnly DueDate { get; set; }

    /// <summary>One-off or annual.</summary>
    public SinkingFundRecurrence Recurrence { get; set; } = SinkingFundRecurrence.None;

    /// <inheritdoc />
    public DateTimeOffset CreatedAt { get; set; }

    /// <inheritdoc />
    public DateTimeOffset UpdatedAt { get; set; }
}
