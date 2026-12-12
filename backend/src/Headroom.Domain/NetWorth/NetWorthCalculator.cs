// Net worth arithmetic (PRJ-001 §5.4, CON-002 §4), pure and free of I/O so it can be tested exhaustively.
// Sign rules, stated once:
//   * A balance is stored as the provider reports it: assets positive, liabilities positive = amount owed.
//   * Net worth = assets - liabilities, so a liability CONTRIBUTES its balance negatively.
//   * Only accounts with include_in_net_worth are counted. Hidden accounts are counted: hiding is a display choice.
//   * Money is exact decimal; sums of two-decimal values need no rounding.
using Headroom.Domain.Common;

namespace Headroom.Domain.NetWorth;

/// <summary>The current balance of one account, as input to <see cref="NetWorthCalculator.Totals"/>.</summary>
/// <param name="Type">Account type.</param>
/// <param name="Classification">Asset or liability.</param>
/// <param name="Balance">Current balance, or <c>null</c> when the provider reported none.</param>
/// <param name="IncludeInNetWorth">The user's include flag.</param>
public readonly record struct BalanceLine(AccountType Type, AccountClassification Classification, decimal? Balance, bool IncludeInNetWorth);

/// <summary>Total of one account type.</summary>
/// <param name="Type">Account type.</param>
/// <param name="Classification">Asset or liability.</param>
/// <param name="Total">Sum of the balances (liabilities: amount owed).</param>
/// <param name="AccountCount">Accounts with a balance in the sum.</param>
public sealed record TypeTotal(AccountType Type, AccountClassification Classification, decimal Total, int AccountCount);

/// <summary>Net worth at one moment.</summary>
/// <param name="Assets">Sum of asset balances.</param>
/// <param name="Liabilities">Sum of liability balances, as a positive number.</param>
/// <param name="NetWorth">Assets minus liabilities.</param>
/// <param name="ByType">Totals per type and classification, ordered by type.</param>
public sealed record NetWorthTotals(decimal Assets, decimal Liabilities, decimal NetWorth, IReadOnlyList<TypeTotal> ByType);

/// <summary>One stored daily balance of an account that counts toward net worth.</summary>
/// <param name="AccountId">Account.</param>
/// <param name="Date">User-local calendar date of the snapshot.</param>
/// <param name="Classification">Asset or liability.</param>
/// <param name="Balance">Balance with the stored sign semantics.</param>
public readonly record struct SnapshotLine(Guid AccountId, DateOnly Date, AccountClassification Classification, decimal Balance);

/// <summary>One point of the history.</summary>
/// <param name="Date">Date of the newest snapshot in the bucket.</param>
/// <param name="Assets">Sum of asset balances.</param>
/// <param name="Liabilities">Sum of liability balances, positive.</param>
/// <param name="NetWorth">Assets minus liabilities.</param>
public sealed record HistoryPoint(DateOnly Date, decimal Assets, decimal Liabilities, decimal NetWorth);

/// <summary>Bucket size of the history.</summary>
public enum HistoryInterval
{
    /// <summary>One point per day.</summary>
    Day,

    /// <summary>One point per ISO week (Monday start).</summary>
    Week,

    /// <summary>One point per calendar month.</summary>
    Month,
}

/// <summary>Net worth calculations.</summary>
public static class NetWorthCalculator
{
    /// <summary>How far from "one month ago" a snapshot may be and still count as that day's comparison.</summary>
    public const int ComparisonToleranceDays = 7;

    /// <summary>The signed amount a balance adds to net worth: assets as is, liabilities negated.</summary>
    /// <param name="classification">Asset or liability.</param>
    /// <param name="balance">Balance; <c>null</c> contributes nothing.</param>
    /// <returns>The contribution.</returns>
    public static decimal Contribution(AccountClassification classification, decimal? balance)
    {
        if (balance is null)
        {
            return 0m;
        }

        return classification == AccountClassification.Liability ? -balance.Value : balance.Value;
    }

    /// <summary>Totals the counted accounts.</summary>
    /// <param name="lines">All accounts' current balances.</param>
    /// <returns>The totals.</returns>
    public static NetWorthTotals Totals(IEnumerable<BalanceLine> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);
        var counted = lines.Where(l => l.IncludeInNetWorth && l.Balance is not null).ToList();
        var assets = counted.Where(l => l.Classification == AccountClassification.Asset).Sum(l => l.Balance!.Value);
        var liabilities = counted.Where(l => l.Classification == AccountClassification.Liability).Sum(l => l.Balance!.Value);
        var byType = counted
            .GroupBy(l => (l.Type, l.Classification))
            .Select(g => new TypeTotal(g.Key.Type, g.Key.Classification, g.Sum(l => l.Balance!.Value), g.Count()))
            .OrderBy(t => t.Type)
            .ThenBy(t => t.Classification)
            .ToList();
        return new NetWorthTotals(assets, liabilities, assets - liabilities, byType);
    }

    /// <summary>
    /// Net worth over time. Each bucket takes, per account, that account's newest snapshot inside the bucket;
    /// nothing is carried forward into buckets where an account has no snapshot.
    /// </summary>
    /// <param name="lines">Snapshots of the counted accounts.</param>
    /// <param name="from">First date, inclusive.</param>
    /// <param name="to">Last date, inclusive.</param>
    /// <param name="interval">Bucket size.</param>
    /// <returns>Points in date order; empty buckets are omitted.</returns>
    public static IReadOnlyList<HistoryPoint> History(IEnumerable<SnapshotLine> lines, DateOnly from, DateOnly to, HistoryInterval interval)
    {
        ArgumentNullException.ThrowIfNull(lines);
        return lines
            .Where(l => l.Date >= from && l.Date <= to)
            .GroupBy(l => BucketStart(l.Date, interval))
            .OrderBy(bucket => bucket.Key)
            .Select(bucket =>
            {
                var newest = bucket.GroupBy(l => l.AccountId).Select(g => g.MaxBy(l => l.Date)).ToList();
                var assets = newest.Where(l => l.Classification == AccountClassification.Asset).Sum(l => l.Balance);
                var liabilities = newest.Where(l => l.Classification == AccountClassification.Liability).Sum(l => l.Balance);
                return new HistoryPoint(newest.Max(l => l.Date), assets, liabilities, assets - liabilities);
            })
            .ToList();
    }

    /// <summary>
    /// Change of net worth against about one month ago: the newest snapshot day on or before <c>today - 1 month</c>
    /// and within <see cref="ComparisonToleranceDays"/> of it. An account with no snapshot that day counts as zero.
    /// </summary>
    /// <param name="currentNetWorth">Net worth now.</param>
    /// <param name="lines">Snapshots of the counted accounts (at least the comparison window).</param>
    /// <param name="today">Today in the user's time zone.</param>
    /// <returns>The change, or <c>null</c> when no snapshot is close enough.</returns>
    public static decimal? ChangeVsLastMonth(decimal currentNetWorth, IEnumerable<SnapshotLine> lines, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(lines);
        var target = today.AddMonths(-1);
        var earliest = target.AddDays(-ComparisonToleranceDays);
        var candidates = lines.Where(l => l.Date >= earliest && l.Date <= target).ToList();
        if (candidates.Count == 0)
        {
            return null;
        }

        var day = candidates.Max(l => l.Date);
        var prior = candidates.Where(l => l.Date == day).Sum(l => Contribution(l.Classification, l.Balance));
        return currentNetWorth - prior;
    }

    private static DateOnly BucketStart(DateOnly date, HistoryInterval interval) => interval switch
    {
        HistoryInterval.Week => date.AddDays(-(((int)date.DayOfWeek + 6) % 7)),
        HistoryInterval.Month => new DateOnly(date.Year, date.Month, 1),
        _ => date,
    };
}
