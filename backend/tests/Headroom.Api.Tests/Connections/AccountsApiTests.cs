// T-041 acceptance over HTTP: accounts list/get/patch and net worth with history.
using System.Net;
using System.Text.Json;
using Headroom.Api.Tests.TestSupport;
using Headroom.Domain.Common;
using Headroom.Domain.Entities;

namespace Headroom.Api.Tests.Connections;

/// <summary>Accounts and net worth API.</summary>
public sealed class AccountsApiTests(ApiDatabase database) : IAsyncLifetime
{
    private IdentityApp _app = null!;
    private DateOnly _today; // in Europe/Berlin, where test users live

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    /// <inheritdoc />
    public ValueTask InitializeAsync()
    {
        _app = new IdentityApp(database);
        // 23:30 UTC is already the next calendar day in Europe/Berlin, so "today" differs between UTC and the user.
        var now = _app.Clock.GetUtcNow();
        var evening = new DateTimeOffset(now.Year, now.Month, now.Day, 23, 30, 0, TimeSpan.Zero);
        evening = evening <= now ? evening.AddDays(1) : evening;
        _app.Clock.SetUtcNow(evening);
        _today = DateOnly.FromDateTime(evening.UtcDateTime).AddDays(1);
        return ValueTask.CompletedTask;
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync() => _app.DisposeAsync();

    /// <summary>Every route needs a session.</summary>
    [Fact]
    public async Task RoutesRequireSignIn()
    {
        using var anonymous = _app.NewBrowser();
        (await anonymous.GetAsync("/api/accounts")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await anonymous.GetAsync($"/api/accounts/{Guid.NewGuid()}")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await anonymous.PatchAsync($"/api/accounts/{Guid.NewGuid()}", new { name = "x" })).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await anonymous.GetAsync("/api/net-worth")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await anonymous.GetAsync("/api/net-worth/history")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    /// <summary>Liabilities subtract, excluded accounts do not count, hidden ones are listed only on request.</summary>
    [Fact]
    public async Task ListAndNetWorthFollowTheRules()
    {
        var (browser, userId) = await NewUserAsync();
        var checking = await AddAccountAsync(userId, "Checking", AccountType.Depository, AccountClassification.Asset, 1000m);
        await AddAccountAsync(userId, "Card", AccountType.Credit, AccountClassification.Liability, 250m);
        await AddAccountAsync(userId, "Old savings", AccountType.Depository, AccountClassification.Asset, 5000m, hidden: true);
        await AddAccountAsync(userId, "Ignored", AccountType.Other, AccountClassification.Asset, 9999m, includeInNetWorth: false);

        using var visible = await browser.GetAsync("/api/accounts");
        var list = await Browser.JsonAsync(visible);
        list.EnumerateArray().Select(a => a.GetProperty("name").GetString()).ShouldBe(["Checking", "Card", "Ignored"], ignoreOrder: true);
        var card = list.EnumerateArray().Single(a => a.GetProperty("name").GetString() == "Card");
        card.GetProperty("netWorthContribution").GetDecimal().ShouldBe(-250m);
        card.GetProperty("classification").GetString().ShouldBe("liability");
        list.EnumerateArray().Single(a => a.GetProperty("name").GetString() == "Ignored").GetProperty("netWorthContribution").GetDecimal().ShouldBe(0m);

        using var all = await browser.GetAsync("/api/accounts?includeHidden=true");
        (await Browser.JsonAsync(all)).GetArrayLength().ShouldBe(4);

        using var worth = await browser.GetAsync("/api/net-worth");
        var body = await Browser.JsonAsync(worth);
        body.GetProperty("assets").GetDecimal().ShouldBe(6000m, "hidden accounts still count");
        body.GetProperty("liabilities").GetDecimal().ShouldBe(250m);
        body.GetProperty("netWorth").GetDecimal().ShouldBe(5750m);
        body.GetProperty("changeVsLastMonth").ValueKind.ShouldBe(JsonValueKind.Null);
        body.GetProperty("byType").EnumerateArray().Select(t => t.GetProperty("type").GetString()).ShouldBe(["credit", "depository"], ignoreOrder: true);

        using var get = await browser.GetAsync($"/api/accounts/{checking}");
        get.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    /// <summary>Patch changes only what is sent, trims the name, and rejects bad names with a field error.</summary>
    [Fact]
    public async Task PatchUpdatesUserFieldsOnly()
    {
        var (browser, userId) = await NewUserAsync();
        var id = await AddAccountAsync(userId, "Checking", AccountType.Depository, AccountClassification.Asset, 10m);

        using var renamed = await browser.PatchAsync($"/api/accounts/{id}", new { name = "  Bills  ", isHidden = true });

        renamed.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await Browser.JsonAsync(renamed);
        body.GetProperty("name").GetString().ShouldBe("Bills");
        body.GetProperty("isHidden").GetBoolean().ShouldBeTrue();
        body.GetProperty("includeInNetWorth").GetBoolean().ShouldBeTrue();
        body.GetProperty("currentBalance").GetDecimal().ShouldBe(10m);

        foreach (var bad in new[] { "", "   ", new string('x', 101), "tab\there" })
        {
            using var response = await browser.PatchAsync($"/api/accounts/{id}", new { name = bad });
            response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
            (await Problem.ReadAsync(response)).Json.GetProperty("errors").TryGetProperty("name", out _).ShouldBeTrue();
        }

        browser.SendAntiforgery = false;
        using var noCsrf = await browser.PatchAsync($"/api/accounts/{id}", new { name = "x" });
        noCsrf.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    /// <summary>Another user's account is a 404 for read and write.</summary>
    [Fact]
    public async Task OtherUsersAccountsAreNotFound()
    {
        var (_, ownerId) = await NewUserAsync();
        var id = await AddAccountAsync(ownerId, "Private", AccountType.Depository, AccountClassification.Asset, 1m);
        var (intruder, _) = await NewUserAsync();

        (await intruder.GetAsync($"/api/accounts/{id}")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await intruder.PatchAsync($"/api/accounts/{id}", new { name = "mine now" })).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await Browser.JsonAsync(await intruder.GetAsync("/api/accounts?includeHidden=true"))).GetArrayLength().ShouldBe(0);
        (await Browser.JsonAsync(await intruder.GetAsync("/api/net-worth"))).GetProperty("netWorth").GetDecimal().ShouldBe(0m);
    }

    /// <summary>The change against last month uses the nearest earlier snapshot.</summary>
    [Fact]
    public async Task ChangeVsLastMonthComparesToTheSnapshot()
    {
        var (browser, userId) = await NewUserAsync();
        var asset = await AddAccountAsync(userId, "Checking", AccountType.Depository, AccountClassification.Asset, 1500m);
        var debt = await AddAccountAsync(userId, "Card", AccountType.Credit, AccountClassification.Liability, 100m);
        var lastMonth = Iso(_today.AddMonths(-1));
        await AddSnapshotAsync(userId, asset, lastMonth, 1000m);
        await AddSnapshotAsync(userId, debt, lastMonth, 200m);

        using var response = await browser.GetAsync("/api/net-worth");

        (await Browser.JsonAsync(response)).GetProperty("changeVsLastMonth").GetDecimal().ShouldBe(1400m - 800m);
    }

    /// <summary>History defaults to the last year ending today in the user's zone, and honors the interval.</summary>
    [Fact]
    public async Task HistoryUsesTheUsersToday()
    {
        var (browser, userId) = await NewUserAsync();
        var asset = await AddAccountAsync(userId, "Checking", AccountType.Depository, AccountClassification.Asset, 1m);
        var debt = await AddAccountAsync(userId, "Card", AccountType.Credit, AccountClassification.Liability, 1m);
        var hidden = await AddAccountAsync(userId, "Excluded", AccountType.Other, AccountClassification.Asset, 1m, includeInNetWorth: false);
        var yearAgo = _today.AddYears(-1);
        await AddSnapshotAsync(userId, asset, Iso(_today), 100m);
        await AddSnapshotAsync(userId, debt, Iso(_today), 30m);
        await AddSnapshotAsync(userId, hidden, Iso(_today), 5000m);
        await AddSnapshotAsync(userId, asset, Iso(_today.AddDays(1)), 999m); // after "today" in the user's zone
        await AddSnapshotAsync(userId, asset, Iso(yearAgo.AddDays(-1)), 999m); // before the default range
        await AddSnapshotAsync(userId, asset, Iso(yearAgo), 50m);

        using var daily = await browser.GetAsync("/api/net-worth/history");
        var points = (await Browser.JsonAsync(daily)).EnumerateArray().ToList();

        points.Select(p => p.GetProperty("date").GetString()).ShouldBe([Iso(yearAgo), Iso(_today)]);
        points[1].GetProperty("netWorth").GetDecimal().ShouldBe(70m);
        points[1].GetProperty("liabilities").GetDecimal().ShouldBe(30m);

    }

    /// <summary>Week and month points take each account's newest snapshot in the bucket (fixed dates, one ISO week and month).</summary>
    [Fact]
    public async Task HistoryBucketsByWeekAndMonth()
    {
        var (browser, userId) = await NewUserAsync();
        var asset = await AddAccountAsync(userId, "Checking", AccountType.Depository, AccountClassification.Asset, 1m);
        var debt = await AddAccountAsync(userId, "Card", AccountType.Credit, AccountClassification.Liability, 1m);
        await AddSnapshotAsync(userId, asset, "2026-06-10", 100m); // Wednesday
        await AddSnapshotAsync(userId, asset, "2026-06-11", 999m);
        await AddSnapshotAsync(userId, debt, "2026-06-10", 30m);
        await AddSnapshotAsync(userId, asset, "2026-06-17", 500m); // next week, same month

        using var monthly = await browser.GetAsync("/api/net-worth/history?from=2026-06-01&to=2026-06-30&interval=month");
        var months = (await Browser.JsonAsync(monthly)).EnumerateArray().ToList();
        months.Count.ShouldBe(1);
        months[0].GetProperty("date").GetString().ShouldBe("2026-06-17");
        months[0].GetProperty("netWorth").GetDecimal().ShouldBe(470m);

        using var weekly = await browser.GetAsync("/api/net-worth/history?from=2026-06-01&to=2026-06-30&interval=week");
        var weeks = (await Browser.JsonAsync(weekly)).EnumerateArray().ToList();
        weeks.Select(w => w.GetProperty("netWorth").GetDecimal()).ShouldBe([969m, 500m]); // no carry-forward: the card has no snapshot in the second week

        using var daily = await browser.GetAsync("/api/net-worth/history?from=2026-06-01&to=2026-06-30&interval=day");
        (await Browser.JsonAsync(daily)).GetArrayLength().ShouldBe(3);
    }

    /// <summary>A reversed or over-long range is a 422 on the offending field.</summary>
    [Fact]
    public async Task HistoryRejectsBadRanges()
    {
        var (browser, _) = await NewUserAsync();

        using var reversed = await browser.GetAsync("/api/net-worth/history?from=2026-12-02&to=2026-12-01");
        reversed.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await Problem.ReadAsync(reversed)).Json.GetProperty("errors").TryGetProperty("from", out _).ShouldBeTrue();

        using var tooLong = await browser.GetAsync("/api/net-worth/history?from=2020-12-01&to=2026-12-01");
        tooLong.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await Problem.ReadAsync(tooLong)).Json.GetProperty("errors").TryGetProperty("to", out _).ShouldBeTrue();

        using var exactlyFive = await browser.GetAsync("/api/net-worth/history?from=2021-12-01&to=2026-12-01");
        exactlyFive.StatusCode.ShouldBe(HttpStatusCode.OK);

        using var badInterval = await browser.GetAsync("/api/net-worth/history?interval=hourly");
        badInterval.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
    }

    private static string Iso(DateOnly date) => date.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

    private async Task<(Browser Browser, Guid UserId)> NewUserAsync()
    {
        var (email, userId) = await _app.CreateUserAsync();
        return (await _app.SignInAsync(email), userId);
    }

    private async Task<Guid> AddAccountAsync(
        Guid userId,
        string name,
        AccountType type,
        AccountClassification classification,
        decimal balance,
        bool hidden = false,
        bool includeInNetWorth = true)
    {
        await using var db = _app.Db(userId);
        var account = new Account
        {
            UserId = userId,
            Name = name,
            Type = type,
            Classification = classification,
            CurrentBalance = balance,
            IsHidden = hidden,
            IncludeInNetWorth = includeInNetWorth,
        };
        db.Accounts.Add(account);
        await db.SaveChangesAsync(Token);
        return account.Id;
    }

    private async Task AddSnapshotAsync(Guid userId, Guid accountId, string date, decimal balance)
    {
        await using var db = _app.Db(userId);
        db.AccountBalanceSnapshots.Add(new AccountBalanceSnapshot
        {
            UserId = userId,
            AccountId = accountId,
            SnapshotDate = DateOnly.Parse(date, System.Globalization.CultureInfo.InvariantCulture),
            Balance = balance,
        });
        await db.SaveChangesAsync(Token);
    }
}
