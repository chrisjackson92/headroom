using Headroom.Domain.Common;
using Headroom.Domain.Entities;
using Headroom.Infrastructure.Persistence;
using Headroom.Infrastructure.Persistence.Identity;

namespace Headroom.Application.Tests.TestSupport;

/// <summary>Creates a user with one row in every user-owned table.</summary>
public static class UserGraph
{
    /// <summary>Inserts a user and a complete set of owned rows.</summary>
    /// <param name="fixture">Database fixture.</param>
    /// <param name="connectionString">Target database, or the shared one.</param>
    /// <returns>The new user's ID.</returns>
    public static async Task<Guid> SeedAsync(PostgresFixture fixture, string? connectionString = null)
    {
        var userId = Guid.CreateVersion7();
        await using var db = fixture.CreateContext(userId, connectionString);
        var tag = userId.ToString("N");
        db.Users.Add(new User
        {
            Id = userId,
            DisplayName = "Test " + tag[..6],
            UserName = tag + "@example.test",
            NormalizedUserName = tag.ToUpperInvariant() + "@EXAMPLE.TEST",
            Email = tag + "@example.test",
            NormalizedEmail = tag.ToUpperInvariant() + "@EXAMPLE.TEST",
            SecurityStamp = Guid.NewGuid().ToString(),
        });
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        await AddOwnedRowsAsync(db, userId);
        return userId;
    }

    /// <summary>Adds a user (no owned rows).</summary>
    /// <param name="fixture">Database fixture.</param>
    /// <param name="connectionString">Target database.</param>
    /// <returns>The user ID.</returns>
    public static async Task<Guid> SeedBareUserAsync(PostgresFixture fixture, string connectionString)
    {
        var userId = Guid.CreateVersion7();
        await using var db = fixture.CreateContext(userId, connectionString);
        var tag = userId.ToString("N");
        db.Users.Add(new User { Id = userId, DisplayName = "Bare", UserName = tag, NormalizedUserName = tag.ToUpperInvariant() });
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        return userId;
    }

    private static async Task AddOwnedRowsAsync(AppDbContext db, Guid userId)
    {
        var ct = TestContext.Current.CancellationToken;
        var connection = new Connection
        {
            UserId = userId,
            Provider = ProviderCode.Plaid,
            Environment = ProviderEnvironment.Sandbox,
            InstitutionName = "Test Bank",
            EncryptedCredential = [1, 2, 3],
            WrappedDataKey = [4, 5, 6],
            KeyVersion = "test",
        };
        db.Connections.Add(connection);
        var account = new Account
        {
            UserId = userId,
            ConnectionId = connection.Id,
            Name = "Checking",
            Type = AccountType.Depository,
            Classification = AccountClassification.Asset,
        };
        db.Accounts.Add(account);
        var group = new Category { UserId = userId, Name = "Group" };
        db.Categories.Add(group);
        await db.SaveChangesAsync(ct);

        var leaf = new Category
        {
            UserId = userId,
            ParentId = group.Id,
            Name = "Car registration",
            Kind = CategoryKind.Sinking,
            Bucket = BudgetBucket.Need,
        };
        db.Categories.Add(leaf);
        db.BudgetProfiles.Add(new BudgetProfile { UserId = userId, BudgetStyleId = 2, NeedsPct = 50, WantsPct = 30, SavingsPct = 20 });
        db.AccountBalanceSnapshots.Add(new AccountBalanceSnapshot
        {
            UserId = userId,
            AccountId = account.Id,
            SnapshotDate = new DateOnly(2026, 12, 1),
            Balance = 100.00m,
        });
        var recurring = new RecurringItem
        {
            UserId = userId,
            Direction = RecurringDirection.Expense,
            Name = "Rent",
            Cadence = Cadence.Monthly,
            ExpectedAmount = 1650m,
            Source = RecurringSource.Manual,
        };
        db.RecurringItems.Add(recurring);
        var month = new BudgetMonth { UserId = userId, Month = new DateOnly(2026, 12, 1) };
        db.BudgetMonths.Add(month);
        var goal = new SavingsGoal
        {
            UserId = userId,
            Name = "Vacation",
            TargetAmount = 2000m,
            ProgressMode = GoalProgressMode.Contributions,
            PlannedMonthlyContribution = 100m,
        };
        db.SavingsGoals.Add(goal);
        await db.SaveChangesAsync(ct);

        var transaction = new Transaction
        {
            UserId = userId,
            AccountId = account.Id,
            PostedDate = new DateOnly(2026, 12, 2),
            Amount = -42.50m,
            Description = "GROCER #12",
            CategoryId = leaf.Id,
            RecurringItemId = recurring.Id,
        };
        db.Transactions.Add(transaction);
        db.CategorizationRules.Add(new CategorizationRule
        {
            UserId = userId,
            Priority = 1,
            MatchField = RuleMatchField.Merchant,
            MatchType = RuleMatchType.Exact,
            MatchValue = "grocer",
            CategoryId = leaf.Id,
        });
        db.CategoryBudgets.Add(new CategoryBudget { UserId = userId, BudgetMonthId = month.Id, CategoryId = leaf.Id, PlannedAmount = 50m });
        db.SinkingFunds.Add(new SinkingFund { UserId = userId, CategoryId = leaf.Id, TargetAmount = 120m, DueDate = new DateOnly(2027, 6, 1) });
        db.SpendingLimits.Add(new SpendingLimit { UserId = userId, Name = "Dining", Period = LimitPeriod.Month, CapAmount = 300m });
        db.AuditEvents.Add(new AuditEvent { UserId = userId, EventType = AuditEventType.Logout });
        db.IdempotencyKeys.Add(new IdempotencyKey { UserId = userId, Key = Guid.NewGuid(), RequestHash = "hash" });
        await db.SaveChangesAsync(ct);

        db.GoalContributions.Add(new GoalContribution
        {
            UserId = userId,
            GoalId = goal.Id,
            ContributionDate = new DateOnly(2026, 12, 3),
            Amount = 25m,
            TransactionId = transaction.Id,
        });
        await db.SaveChangesAsync(ct);
    }
}
