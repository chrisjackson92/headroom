using Headroom.Domain.Common;

namespace Headroom.Domain.Entities;

/// <summary>A posted or pending transaction (BLU-002 §3.8). Amount sign: inflow positive, outflow negative.</summary>
public sealed class Transaction : IUserOwned, IHasTimestamps
{
    /// <summary>UUID v7 primary key.</summary>
    public Guid Id { get; set; }

    /// <inheritdoc />
    public Guid UserId { get; set; }

    /// <summary>Account the transaction belongs to.</summary>
    public Guid AccountId { get; set; }

    /// <summary>Provider transaction ID.</summary>
    public string? ExternalTransactionId { get; set; }

    /// <summary>Provider ID of the pending transaction this posted one replaces.</summary>
    public string? PendingExternalId { get; set; }

    /// <summary>SHA-256 dedupe hash for CSV imports (V2).</summary>
    public string? ImportHash { get; set; }

    /// <summary>Not yet posted.</summary>
    public bool IsPending { get; set; }

    /// <summary>Posting date; the budget month derives from it.</summary>
    public DateOnly PostedDate { get; set; }

    /// <summary>Authorization date, if known.</summary>
    public DateOnly? AuthorizedDate { get; set; }

    /// <summary>Signed amount, never zero: inflow +, outflow −.</summary>
    public decimal Amount { get; set; }

    /// <summary>ISO 4217 currency code.</summary>
    public string Currency { get; set; } = "USD";

    /// <summary>Raw provider description.</summary>
    public required string Description { get; set; }

    /// <summary>Cleaned merchant name.</summary>
    public string? MerchantName { get; set; }

    /// <summary>Normalized merchant key used by rules and recurring detection.</summary>
    public string? MerchantKey { get; set; }

    /// <summary>Provider category code, e.g. a Plaid PFC detailed code.</summary>
    public string? ProviderCategory { get; set; }

    /// <summary>Assigned category; <c>null</c> = Uncategorized.</summary>
    public Guid? CategoryId { get; set; }

    /// <summary>Where the category came from.</summary>
    public CategorySource CategorySource { get; set; } = CategorySource.None;

    /// <summary>Matched recurring item.</summary>
    public Guid? RecurringItemId { get; set; }

    /// <summary>Shared by both legs of a detected internal transfer.</summary>
    public Guid? TransferPairId { get; set; }

    /// <summary>Hidden from all budgets and reports.</summary>
    public bool IsExcluded { get; set; }

    /// <summary>User notes, at most 500 characters.</summary>
    public string? Notes { get; set; }

    /// <inheritdoc />
    public DateTimeOffset CreatedAt { get; set; }

    /// <inheritdoc />
    public DateTimeOffset UpdatedAt { get; set; }
}
