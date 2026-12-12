// Net worth now and over time (CON-002 §4). The arithmetic is in Headroom.Domain.NetWorth; this class only loads
// rows and applies the user's time zone, which decides what "today" is.
using Headroom.Application.Abstractions;
using Headroom.Application.Exceptions;
using Headroom.Domain.NetWorth;
using Microsoft.EntityFrameworkCore;

namespace Headroom.Application.Features.Accounts;

/// <summary>Net worth for the signed-in user.</summary>
public sealed class NetWorthService(IAppDbContext db, ICurrentUser currentUser, IUserTimeZones zones, TimeProvider time)
{
    /// <summary>Longest range the history accepts (CON-002 §4).</summary>
    public const int MaxHistoryYears = 5;

    private Guid UserId => currentUser.UserId
        ?? throw new InvalidOperationException("Net worth needs a signed-in user.");

    /// <summary>Net worth right now, with the change against about one month ago.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The figures.</returns>
    public async Task<NetWorthDto> GetAsync(CancellationToken cancellationToken)
    {
        var accounts = await db.Accounts.AsNoTracking().ToListAsync(cancellationToken);
        var totals = NetWorthCalculator.Totals(accounts.Select(a => new BalanceLine(a.Type, a.Classification, a.CurrentBalance, a.IncludeInNetWorth)));

        var today = await TodayAsync(cancellationToken);
        var windowEnd = today.AddMonths(-1);
        var windowStart = windowEnd.AddDays(-NetWorthCalculator.ComparisonToleranceDays);
        var snapshots = await db.AccountBalanceSnapshots.AsNoTracking()
            .Where(s => s.SnapshotDate >= windowStart && s.SnapshotDate <= windowEnd)
            .ToListAsync(cancellationToken);
        var counted = accounts.Where(a => a.IncludeInNetWorth).ToDictionary(a => a.Id);
        var lines = snapshots
            .Where(s => counted.ContainsKey(s.AccountId))
            .Select(s => new SnapshotLine(s.AccountId, s.SnapshotDate, counted[s.AccountId].Classification, s.Balance));

        return new NetWorthDto(
            time.GetUtcNow(),
            totals.Assets,
            totals.Liabilities,
            totals.NetWorth,
            NetWorthCalculator.ChangeVsLastMonth(totals.NetWorth, lines, today),
            totals.ByType.Select(t => new NetWorthByTypeDto(t.Type, t.Classification, t.Total, t.AccountCount)).ToList());
    }

    /// <summary>Net worth between two dates. Defaults: <c>to</c> = today, <c>from</c> = one year before <c>to</c>, daily.</summary>
    /// <param name="from">First date, inclusive.</param>
    /// <param name="to">Last date, inclusive.</param>
    /// <param name="interval">Bucket size.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Points in date order.</returns>
    /// <exception cref="DomainValidationException"><c>from</c> is after <c>to</c>, or the range exceeds five years.</exception>
    public async Task<IReadOnlyList<NetWorthPointDto>> HistoryAsync(
        DateOnly? from, DateOnly? to, NetWorthInterval? interval, CancellationToken cancellationToken)
    {
        var last = to ?? await TodayAsync(cancellationToken);
        var first = from ?? last.AddYears(-1);
        if (first > last)
        {
            throw DomainValidationException.ForField("from", "'from' must not be after 'to'.");
        }

        if (last > first.AddYears(MaxHistoryYears))
        {
            throw DomainValidationException.ForField("to", $"The range must not exceed {MaxHistoryYears} years.");
        }

        var counted = await db.Accounts.AsNoTracking().Where(a => a.IncludeInNetWorth).ToDictionaryAsync(a => a.Id, cancellationToken);
        var snapshots = await db.AccountBalanceSnapshots.AsNoTracking()
            .Where(s => s.SnapshotDate >= first && s.SnapshotDate <= last)
            .ToListAsync(cancellationToken);
        var lines = snapshots
            .Where(s => counted.ContainsKey(s.AccountId))
            .Select(s => new SnapshotLine(s.AccountId, s.SnapshotDate, counted[s.AccountId].Classification, s.Balance));

        var bucket = (interval ?? NetWorthInterval.Day) switch
        {
            NetWorthInterval.Week => HistoryInterval.Week,
            NetWorthInterval.Month => HistoryInterval.Month,
            _ => HistoryInterval.Day,
        };
        return NetWorthCalculator.History(lines, first, last, bucket)
            .Select(p => new NetWorthPointDto(p.Date, p.Assets, p.Liabilities, p.NetWorth))
            .ToList();
    }

    private async Task<DateOnly> TodayAsync(CancellationToken cancellationToken)
    {
        var zone = await zones.GetAsync(UserId, cancellationToken);
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(time.GetUtcNow(), zone).DateTime);
    }
}

/// <summary>Writes the daily balance rows that net worth history is built from (BLU-002 §3.6).</summary>
public sealed class BalanceSnapshotService(IAppDbContext db, ICurrentUser currentUser, IUserTimeZones zones, TimeProvider time)
{
    /// <summary>
    /// Stores today's balance of every open account that has one, for the user-local date. Running it again
    /// the same day rewrites the same rows.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The number of accounts stored.</returns>
    public async Task<int> SnapshotTodayAsync(CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId ?? throw new InvalidOperationException("Snapshots need a user.");
        var zone = await zones.GetAsync(userId, cancellationToken);
        var now = time.GetUtcNow();
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, zone).DateTime);

        var accounts = await db.Accounts.AsNoTracking()
            .Where(a => a.CurrentBalance != null && a.ClosedAt == null)
            .Select(a => new { a.Id, Balance = a.CurrentBalance!.Value })
            .ToListAsync(cancellationToken);
        var existing = await db.AccountBalanceSnapshots.Where(s => s.SnapshotDate == today).ToDictionaryAsync(s => s.AccountId, cancellationToken);
        foreach (var account in accounts)
        {
            if (existing.TryGetValue(account.Id, out var row))
            {
                row.Balance = account.Balance;
            }
            else
            {
                db.AccountBalanceSnapshots.Add(new Domain.Entities.AccountBalanceSnapshot
                {
                    AccountId = account.Id,
                    SnapshotDate = today,
                    UserId = userId,
                    Balance = account.Balance,
                    CreatedAt = now,
                });
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        return accounts.Count;
    }
}
