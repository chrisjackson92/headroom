using Headroom.Domain.Common;

namespace Headroom.Domain.Entities;

/// <summary>A contribution to, or withdrawal from, a savings goal (BLU-002 §3.15).</summary>
public sealed class GoalContribution : IUserOwned
{
    /// <summary>UUID v7 primary key.</summary>
    public Guid Id { get; set; }

    /// <inheritdoc />
    public Guid UserId { get; set; }

    /// <summary>Goal receiving the contribution.</summary>
    public Guid GoalId { get; set; }

    /// <summary>Contribution date.</summary>
    public DateOnly ContributionDate { get; set; }

    /// <summary>Signed amount, never zero; negative = withdrawal.</summary>
    public decimal Amount { get; set; }

    /// <summary>Optional funding transaction.</summary>
    public Guid? TransactionId { get; set; }

    /// <summary>Optional note.</summary>
    public string? Note { get; set; }

    /// <summary>UTC instant the row was inserted.</summary>
    public DateTimeOffset CreatedAt { get; set; }
}
