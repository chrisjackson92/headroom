namespace Headroom.Domain.Entities;

/// <summary>A preset needs/wants/savings split (BLU-002 §3.2). System seed data; not user-owned.</summary>
public sealed class BudgetStyle
{
    /// <summary>Stable seed ID.</summary>
    public short Id { get; set; }

    /// <summary>Stable code, e.g. <c>balanced</c>.</summary>
    public required string Code { get; set; }

    /// <summary>Display name.</summary>
    public required string Name { get; set; }

    /// <summary>One-line description.</summary>
    public required string Description { get; set; }

    /// <summary>Needs percentage, 0–100.</summary>
    public short NeedsPct { get; set; }

    /// <summary>Wants percentage, 0–100.</summary>
    public short WantsPct { get; set; }

    /// <summary>Savings percentage, 0–100. The three sum to 100.</summary>
    public short SavingsPct { get; set; }

    /// <summary>True for exactly one style.</summary>
    public bool IsDefault { get; set; }

    /// <summary>Display order.</summary>
    public short SortOrder { get; set; }
}
