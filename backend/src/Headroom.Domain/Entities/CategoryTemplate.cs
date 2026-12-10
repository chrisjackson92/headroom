using Headroom.Domain.Common;

namespace Headroom.Domain.Entities;

/// <summary>System category template copied into each user's categories at sign-up (BLU-002 §3.18, BLU-002-SD §2.2).</summary>
public sealed class CategoryTemplate
{
    /// <summary>Stable code and primary key, e.g. <c>food.groceries</c>.</summary>
    public required string Code { get; set; }

    /// <summary>Parent group code; <c>null</c> for a group.</summary>
    public string? ParentCode { get; set; }

    /// <summary>Display name.</summary>
    public required string Name { get; set; }

    /// <summary>Leaf kind; <c>null</c> for groups.</summary>
    public CategoryKind? Kind { get; set; }

    /// <summary>Bucket for spending leaves.</summary>
    public BudgetBucket? Bucket { get; set; }

    /// <summary>Display order within the parent.</summary>
    public short SortOrder { get; set; }
}
