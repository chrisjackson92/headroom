using Headroom.Domain.Common;

namespace Headroom.Domain.Entities;

/// <summary>A spending cap per week, month or year (BLU-002 §3.16).</summary>
public sealed class SpendingLimit : IUserOwned, IHasTimestamps
{
    /// <summary>UUID v7 primary key.</summary>
    public Guid Id { get; set; }

    /// <inheritdoc />
    public Guid UserId { get; set; }

    /// <summary>Display name.</summary>
    public required string Name { get; set; }

    /// <summary>Category (a group includes its children); <c>null</c> = all flexible spending.</summary>
    public Guid? CategoryId { get; set; }

    /// <summary>Period length.</summary>
    public LimitPeriod Period { get; set; }

    /// <summary>Cap, greater than zero.</summary>
    public decimal CapAmount { get; set; }

    /// <summary>Whether the limit is evaluated.</summary>
    public bool IsActive { get; set; } = true;

    /// <inheritdoc />
    public DateTimeOffset CreatedAt { get; set; }

    /// <inheritdoc />
    public DateTimeOffset UpdatedAt { get; set; }
}
