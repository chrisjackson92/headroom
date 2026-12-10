using Headroom.Domain.Common;

namespace Headroom.Domain.Entities;

/// <summary>
/// A per-user category in a two-level tree (BLU-002 §3.7). Groups have no parent, kind or bucket;
/// income and transfer leaves have a kind and no bucket; spending leaves have both.
/// </summary>
public sealed class Category : IUserOwned, IHasTimestamps
{
    /// <summary>UUID v7 primary key.</summary>
    public Guid Id { get; set; }

    /// <inheritdoc />
    public Guid UserId { get; set; }

    /// <summary>Parent group; <c>null</c> for a group.</summary>
    public Guid? ParentId { get; set; }

    /// <summary>Source template code when copied from <c>category_templates</c>.</summary>
    public string? TemplateCode { get; set; }

    /// <summary>Display name, at most 60 characters.</summary>
    public required string Name { get; set; }

    /// <summary>Leaf kind; <c>null</c> for groups.</summary>
    public CategoryKind? Kind { get; set; }

    /// <summary>50/30/20 bucket for spending leaves.</summary>
    public BudgetBucket? Bucket { get; set; }

    /// <summary>Archived instead of deleted when history exists.</summary>
    public bool IsArchived { get; set; }

    /// <summary>Display order.</summary>
    public short SortOrder { get; set; }

    /// <inheritdoc />
    public DateTimeOffset CreatedAt { get; set; }

    /// <inheritdoc />
    public DateTimeOffset UpdatedAt { get; set; }
}
