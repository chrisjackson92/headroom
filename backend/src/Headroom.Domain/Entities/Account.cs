using Headroom.Domain.Common;

namespace Headroom.Domain.Entities;

/// <summary>A bank, card, loan or investment account (BLU-002 §3.5). Full account numbers are never stored.</summary>
public sealed class Account : IUserOwned, IHasTimestamps
{
    /// <summary>UUID v7 primary key.</summary>
    public Guid Id { get; set; }

    /// <inheritdoc />
    public Guid UserId { get; set; }

    /// <summary>Source connection; <c>null</c> for manual accounts or kept history.</summary>
    public Guid? ConnectionId { get; set; }

    /// <summary>Provider account ID.</summary>
    public string? ExternalAccountId { get; set; }

    /// <summary>User-editable display name.</summary>
    public required string Name { get; set; }

    /// <summary>Institution's official name.</summary>
    public string? OfficialName { get; set; }

    /// <summary>Last four digits only.</summary>
    public string? Mask { get; set; }

    /// <summary>Account type.</summary>
    public AccountType Type { get; set; }

    /// <summary>Provider subtype, e.g. <c>checking</c>.</summary>
    public string? Subtype { get; set; }

    /// <summary>Asset or liability.</summary>
    public AccountClassification Classification { get; set; }

    /// <summary>ISO 4217 currency code. MVP: USD only.</summary>
    public string Currency { get; set; } = "USD";

    /// <summary>Provider's current balance (liabilities: positive = owed).</summary>
    public decimal? CurrentBalance { get; set; }

    /// <summary>Provider's available balance.</summary>
    public decimal? AvailableBalance { get; set; }

    /// <summary>Credit limit, if any.</summary>
    public decimal? CreditLimit { get; set; }

    /// <summary>When the balances were reported.</summary>
    public DateTimeOffset? BalanceAsOf { get; set; }

    /// <summary>Counted in net worth.</summary>
    public bool IncludeInNetWorth { get; set; } = true;

    /// <summary>Counted in budgets. Ingest sets <c>false</c> for investment accounts.</summary>
    public bool IncludeInBudget { get; set; } = true;

    /// <summary>Hidden from lists.</summary>
    public bool IsHidden { get; set; }

    /// <summary>When the account was closed.</summary>
    public DateTimeOffset? ClosedAt { get; set; }

    /// <inheritdoc />
    public DateTimeOffset CreatedAt { get; set; }

    /// <inheritdoc />
    public DateTimeOffset UpdatedAt { get; set; }
}
