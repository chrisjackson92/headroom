// T-041 acceptance (Domain half): liabilities subtract, excluded accounts are left out, history buckets and the
// month-over-month change behave at their edges.
using FsCheck;
using FsCheck.Xunit;
using Headroom.Domain.Common;
using Headroom.Domain.NetWorth;

namespace Headroom.Domain.Tests;

/// <summary>Tests of <see cref="NetWorthCalculator"/>.</summary>
public sealed class NetWorthCalculatorTests
{
    private static readonly DateOnly Today = new(2026, 12, 11);

    /// <summary>A liability reduces net worth by what is owed; an asset adds its balance.</summary>
    [Fact]
    public void LiabilitiesSubtract()
    {
        var totals = NetWorthCalculator.Totals(
        [
            Line(AccountType.Depository, AccountClassification.Asset, 1000m),
            Line(AccountType.Investment, AccountClassification.Asset, 500.25m),
            Line(AccountType.Credit, AccountClassification.Liability, 300m),
            Line(AccountType.Loan, AccountClassification.Liability, 200m),
        ]);

        totals.Assets.ShouldBe(1500.25m);
        totals.Liabilities.ShouldBe(500m);
        totals.NetWorth.ShouldBe(1000.25m);
        totals.ByType.Select(t => (t.Type, t.Total, t.AccountCount)).ShouldBe(
        [
            (AccountType.Depository, 1000m, 1),
            (AccountType.Credit, 300m, 1),
            (AccountType.Loan, 200m, 1),
            (AccountType.Investment, 500.25m, 1),
        ],
        ignoreOrder: true);
    }

    /// <summary>Accounts excluded by the user and accounts without a balance are not counted.</summary>
    [Fact]
    public void ExcludedAndBalancelessAccountsAreIgnored()
    {
        var totals = NetWorthCalculator.Totals(
        [
            Line(AccountType.Depository, AccountClassification.Asset, 100m),
            Line(AccountType.Depository, AccountClassification.Asset, 9999m, include: false),
            Line(AccountType.Credit, AccountClassification.Liability, null),
            Line(AccountType.Credit, AccountClassification.Liability, 50m, include: false),
        ]);

        totals.NetWorth.ShouldBe(100m);
        totals.ByType.Single().AccountCount.ShouldBe(1);
        NetWorthCalculator.Totals([]).NetWorth.ShouldBe(0m);
    }

    /// <summary>Contribution is signed by classification and zero without a balance.</summary>
    [Fact]
    public void ContributionIsSigned()
    {
        NetWorthCalculator.Contribution(AccountClassification.Asset, 10m).ShouldBe(10m);
        NetWorthCalculator.Contribution(AccountClassification.Liability, 10m).ShouldBe(-10m);
        NetWorthCalculator.Contribution(AccountClassification.Liability, null).ShouldBe(0m);
    }

    /// <summary>Net worth always equals the sum of the signed contributions of the counted accounts.</summary>
    /// <param name="balances">Random balances in cents.</param>
    /// <param name="flags">Random classification and include flags.</param>
    /// <returns>Whether the identity held.</returns>
    [Property]
    public bool NetWorthIsTheSumOfContributions(int[] balances, bool[] flags)
    {
        var kinds = flags ?? [];
        var lines = (balances ?? []).Select((b, i) =>
            Line(
                AccountType.Other,
                kinds.Length > i && kinds[i] ? AccountClassification.Asset : AccountClassification.Liability,
                b / 100m,
                include: i % 3 != 0)).ToList();
        var expected = lines.Where(l => l.IncludeInNetWorth).Sum(l => NetWorthCalculator.Contribution(l.Classification, l.Balance));

        var totals = NetWorthCalculator.Totals(lines);

        return totals.NetWorth == expected && totals.NetWorth == totals.Assets - totals.Liabilities;
    }

    /// <summary>The order of the accounts never matters.</summary>
    /// <param name="balances">Random balances in cents.</param>
    /// <returns>Whether reversing gave the same totals.</returns>
    [Property]
    public bool OrderDoesNotMatter(int[] balances)
    {
        var lines = (balances ?? []).Select((b, i) => Line(AccountType.Depository, i % 2 == 0 ? AccountClassification.Asset : AccountClassification.Liability, b / 100m)).ToList();

        return NetWorthCalculator.Totals(lines).NetWorth == NetWorthCalculator.Totals(Enumerable.Reverse(lines)).NetWorth;
    }

    /// <summary>Day buckets give one point per day, ignoring dates outside the range.</summary>
    [Fact]
    public void DayHistoryIsOnePointPerDayInRange()
    {
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        var lines = new[]
        {
            Snap(a, "2026-12-01", AccountClassification.Asset, 100m),
            Snap(b, "2026-12-01", AccountClassification.Liability, 40m),
            Snap(a, "2026-12-02", AccountClassification.Asset, 110m),
            Snap(a, "2026-11-30", AccountClassification.Asset, 999m),
            Snap(a, "2026-12-09", AccountClassification.Asset, 999m),
        };

        var points = NetWorthCalculator.History(lines, new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 8), HistoryInterval.Day);

        points.Select(p => (p.Date, p.Assets, p.Liabilities, p.NetWorth)).ShouldBe(
        [
            (new DateOnly(2026, 12, 1), 100m, 40m, 60m),
            (new DateOnly(2026, 12, 2), 110m, 0m, 110m),
        ]);
    }

    /// <summary>A week or month point uses each account's newest snapshot inside the bucket.</summary>
    [Fact]
    public void WeekAndMonthTakeTheNewestSnapshotPerAccount()
    {
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        var lines = new[]
        {
            Snap(a, "2026-12-07", AccountClassification.Asset, 100m), // Monday
            Snap(a, "2026-12-10", AccountClassification.Asset, 130m),
            Snap(b, "2026-12-08", AccountClassification.Liability, 20m),
            Snap(a, "2026-12-14", AccountClassification.Asset, 500m), // next week
        };
        var from = new DateOnly(2026, 12, 1);
        var to = new DateOnly(2026, 12, 31);

        var weeks = NetWorthCalculator.History(lines, from, to, HistoryInterval.Week);
        var months = NetWorthCalculator.History(lines, from, to, HistoryInterval.Month);

        weeks.Select(p => (p.Date, p.NetWorth)).ShouldBe([(new DateOnly(2026, 12, 10), 110m), (new DateOnly(2026, 12, 14), 500m)]);
        months.Single().Date.ShouldBe(new DateOnly(2026, 12, 14));
        months.Single().NetWorth.ShouldBe(480m);
        NetWorthCalculator.History([], from, to, HistoryInterval.Day).ShouldBeEmpty();
    }

    /// <summary>Sunday belongs to the week that started on the previous Monday.</summary>
    [Fact]
    public void SundayClosesTheIsoWeek()
    {
        var a = Guid.NewGuid();
        var lines = new[] { Snap(a, "2026-12-06", AccountClassification.Asset, 1m), Snap(a, "2026-12-07", AccountClassification.Asset, 2m) };

        var weeks = NetWorthCalculator.History(lines, new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31), HistoryInterval.Week);

        weeks.Count.ShouldBe(2);
    }

    /// <summary>The change compares against the newest snapshot day within a week before one month ago.</summary>
    [Fact]
    public void ChangeVsLastMonthUsesTheNearestEarlierSnapshot()
    {
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        var lines = new[]
        {
            Snap(a, "2026-11-11", AccountClassification.Asset, 1000m),
            Snap(b, "2026-11-11", AccountClassification.Liability, 200m),
            Snap(a, "2026-11-08", AccountClassification.Asset, 5m),
            Snap(a, "2026-11-12", AccountClassification.Asset, 5m),
        };

        NetWorthCalculator.ChangeVsLastMonth(1300m, lines, Today).ShouldBe(500m);
    }

    /// <summary>Without a snapshot in the window there is no change to report.</summary>
    [Fact]
    public void ChangeVsLastMonthIsNullWithoutAComparison()
    {
        var a = Guid.NewGuid();

        NetWorthCalculator.ChangeVsLastMonth(1m, [], Today).ShouldBeNull();
        NetWorthCalculator.ChangeVsLastMonth(1m, [Snap(a, "2026-11-03", AccountClassification.Asset, 1m)], Today).ShouldBeNull();
        NetWorthCalculator.ChangeVsLastMonth(1m, [Snap(a, "2026-11-12", AccountClassification.Asset, 1m)], Today).ShouldBeNull();
        NetWorthCalculator.ChangeVsLastMonth(1m, [Snap(a, "2026-11-04", AccountClassification.Asset, 1m)], Today).ShouldBe(0m);
    }

    private static BalanceLine Line(AccountType type, AccountClassification classification, decimal? balance, bool include = true) =>
        new(type, classification, balance, include);

    private static SnapshotLine Snap(Guid account, string date, AccountClassification classification, decimal balance) =>
        new(account, DateOnly.Parse(date, System.Globalization.CultureInfo.InvariantCulture), classification, balance);
}
