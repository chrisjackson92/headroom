using Headroom.Domain.Common;

namespace Headroom.Domain.Entities;

/// <summary>A user rule that assigns a category; lower priority runs first, first match wins (BLU-002 §3.9).</summary>
public sealed class CategorizationRule : IUserOwned, IHasTimestamps
{
    /// <summary>UUID v7 primary key.</summary>
    public Guid Id { get; set; }

    /// <inheritdoc />
    public Guid UserId { get; set; }

    /// <summary>Evaluation order; lower first.</summary>
    public int Priority { get; set; }

    /// <summary>Field compared.</summary>
    public RuleMatchField MatchField { get; set; }

    /// <summary>Comparison used.</summary>
    public RuleMatchType MatchType { get; set; }

    /// <summary>Value compared case-insensitively, 1–100 characters.</summary>
    public required string MatchValue { get; set; }

    /// <summary>Optional minimum absolute amount.</summary>
    public decimal? AmountMin { get; set; }

    /// <summary>Optional maximum absolute amount.</summary>
    public decimal? AmountMax { get; set; }

    /// <summary>Optional account scope.</summary>
    public Guid? AccountId { get; set; }

    /// <summary>Category assigned on match.</summary>
    public Guid CategoryId { get; set; }

    /// <summary>Whether the rule is evaluated.</summary>
    public bool IsActive { get; set; } = true;

    /// <inheritdoc />
    public DateTimeOffset CreatedAt { get; set; }

    /// <inheritdoc />
    public DateTimeOffset UpdatedAt { get; set; }
}
