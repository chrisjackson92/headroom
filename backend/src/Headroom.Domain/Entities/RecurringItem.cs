using Headroom.Domain.Common;

namespace Headroom.Domain.Entities;

/// <summary>A recurring bill or income stream (BLU-002 §3.10). Only confirmed items feed Safe-to-Spend.</summary>
public sealed class RecurringItem : IUserOwned, IHasTimestamps
{
    /// <summary>UUID v7 primary key.</summary>
    public Guid Id { get; set; }

    /// <inheritdoc />
    public Guid UserId { get; set; }

    /// <summary>Income or expense.</summary>
    public RecurringDirection Direction { get; set; }

    /// <summary>Display name.</summary>
    public required string Name { get; set; }

    /// <summary>Merchant matching key.</summary>
    public string? MerchantKey { get; set; }

    /// <summary>Category for matched transactions.</summary>
    public Guid? CategoryId { get; set; }

    /// <summary>Expected account.</summary>
    public Guid? AccountId { get; set; }

    /// <summary>Recurrence cadence.</summary>
    public Cadence Cadence { get; set; }

    /// <summary>Expected absolute amount; sign comes from <see cref="Direction"/>.</summary>
    public decimal ExpectedAmount { get; set; }

    /// <summary>Allowed deviation, 0–50 percent.</summary>
    public short AmountTolerancePct { get; set; } = 10;

    /// <summary>Next expected occurrence.</summary>
    public DateOnly? NextExpectedDate { get; set; }

    /// <summary>Last matched occurrence.</summary>
    public DateOnly? LastSeenDate { get; set; }

    /// <summary>Review state.</summary>
    public RecurringStatus Status { get; set; } = RecurringStatus.Suggested;

    /// <summary>Detected or manual.</summary>
    public RecurringSource Source { get; set; }

    /// <inheritdoc />
    public DateTimeOffset CreatedAt { get; set; }

    /// <inheritdoc />
    public DateTimeOffset UpdatedAt { get; set; }
}
