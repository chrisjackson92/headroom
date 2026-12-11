using Headroom.Domain.Common;

namespace Headroom.Domain.Entities;

/// <summary>Daily balance history for net worth (BLU-002 §3.6). Key: (account, snapshot date).</summary>
public sealed class AccountBalanceSnapshot : IUserOwned
{
    /// <summary>Account the balance belongs to.</summary>
    public Guid AccountId { get; set; }

    /// <summary>Calendar date in the user's time zone.</summary>
    public DateOnly SnapshotDate { get; set; }

    /// <inheritdoc />
    public Guid UserId { get; set; }

    /// <summary>Balance with the same sign semantics as <see cref="Account.CurrentBalance"/>.</summary>
    public decimal Balance { get; set; }

    /// <summary>UTC instant the row was inserted.</summary>
    public DateTimeOffset CreatedAt { get; set; }
}
