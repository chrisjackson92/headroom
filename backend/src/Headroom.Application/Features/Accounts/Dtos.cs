// Request and response bodies of the accounts and net worth routes (CON-002 §4). Money is `decimal` (CON-001 §8:
// JSON numbers, two decimals, inflow positive and outflow negative).
using Headroom.Application.Common;
using Headroom.Domain.Common;

namespace Headroom.Application.Features.Accounts;

/// <summary>Account fields shown inside a connection (CON-002 §3 <c>AccountSummaryDto</c>).</summary>
/// <param name="Id">Account ID.</param>
/// <param name="Name">Display name.</param>
/// <param name="Mask">Last four digits, if known.</param>
/// <param name="Type">Account type.</param>
/// <param name="Subtype">Provider subtype, e.g. <c>checking</c>.</param>
public sealed record AccountSummaryDto(Guid Id, string Name, string? Mask, AccountType Type, string? Subtype);

/// <summary>An account with balances and flags (CON-002 §4 <c>AccountDto</c>).</summary>
/// <param name="Id">Account ID.</param>
/// <param name="Name">Display name.</param>
/// <param name="Mask">Last four digits, if known.</param>
/// <param name="Type">Account type.</param>
/// <param name="Subtype">Provider subtype.</param>
/// <param name="ConnectionId">Source connection, or <c>null</c> for manual accounts and kept history.</param>
/// <param name="InstitutionName">Institution display name.</param>
/// <param name="OfficialName">Institution's official account name.</param>
/// <param name="Classification">Asset or liability.</param>
/// <param name="CurrentBalance">Current balance (liabilities: positive = owed).</param>
/// <param name="AvailableBalance">Available balance.</param>
/// <param name="CreditLimit">Credit limit.</param>
/// <param name="BalanceAsOf">When the balances were reported.</param>
/// <param name="NetWorthContribution">Signed contribution to net worth: liabilities negative.</param>
/// <param name="IncludeInNetWorth">Counted in net worth.</param>
/// <param name="IncludeInBudget">Counted in budgets.</param>
/// <param name="IsHidden">Hidden from lists.</param>
/// <param name="ClosedAt">When the account was closed.</param>
public sealed record AccountDto(
    Guid Id,
    string Name,
    string? Mask,
    AccountType Type,
    string? Subtype,
    Guid? ConnectionId,
    string? InstitutionName,
    string? OfficialName,
    AccountClassification Classification,
    decimal? CurrentBalance,
    decimal? AvailableBalance,
    decimal? CreditLimit,
    DateTimeOffset? BalanceAsOf,
    decimal NetWorthContribution,
    bool IncludeInNetWorth,
    bool IncludeInBudget,
    bool IsHidden,
    DateTimeOffset? ClosedAt);

/// <summary>Body of <c>PATCH /api/accounts/{id}</c>. An omitted field is unchanged.</summary>
/// <param name="Name">New display name.</param>
/// <param name="IncludeInNetWorth">Counted in net worth.</param>
/// <param name="IncludeInBudget">Counted in budgets.</param>
/// <param name="IsHidden">Hidden from lists.</param>
public sealed record UpdateAccountRequest(
    [property: OptionalField] string? Name = null,
    [property: OptionalField] bool? IncludeInNetWorth = null,
    [property: OptionalField] bool? IncludeInBudget = null,
    [property: OptionalField] bool? IsHidden = null);

/// <summary>Net worth right now (CON-002 §4 <c>NetWorthDto</c>).</summary>
/// <param name="AsOf">When the figures were computed.</param>
/// <param name="Assets">Total assets.</param>
/// <param name="Liabilities">Total liabilities, as a positive number.</param>
/// <param name="NetWorth">Assets minus liabilities.</param>
/// <param name="ChangeVsLastMonth">Change against the snapshot a month ago, or <c>null</c> without one.</param>
/// <param name="ByType">Totals per account type.</param>
public sealed record NetWorthDto(
    DateTimeOffset AsOf,
    decimal Assets,
    decimal Liabilities,
    decimal NetWorth,
    decimal? ChangeVsLastMonth,
    IReadOnlyList<NetWorthByTypeDto> ByType);

/// <summary>Net worth contribution of one account type.</summary>
/// <param name="Type">Account type.</param>
/// <param name="Classification">Asset or liability.</param>
/// <param name="Total">Total balance of the included accounts, as a positive number.</param>
/// <param name="AccountCount">Number of included accounts.</param>
public sealed record NetWorthByTypeDto(AccountType Type, AccountClassification Classification, decimal Total, int AccountCount);

/// <summary>One point of the net worth history (CON-002 §4).</summary>
/// <param name="Date">User-local calendar date.</param>
/// <param name="Assets">Total assets.</param>
/// <param name="Liabilities">Total liabilities, as a positive number.</param>
/// <param name="NetWorth">Assets minus liabilities.</param>
public sealed record NetWorthPointDto(DateOnly Date, decimal Assets, decimal Liabilities, decimal NetWorth);

/// <summary>Bucket size of the net worth history.</summary>
public enum NetWorthInterval
{
    /// <summary>One point per day.</summary>
    Day,

    /// <summary>One point per week.</summary>
    Week,

    /// <summary>One point per month.</summary>
    Month,
}
