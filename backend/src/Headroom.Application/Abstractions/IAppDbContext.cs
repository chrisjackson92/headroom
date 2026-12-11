using Headroom.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Headroom.Application.Abstractions;

/// <summary>
/// The application's unit of work (BLU-003 §1.1, §4.2). Services query these sets directly; there is no
/// repository layer. Every user-owned set is already scoped to <see cref="ICurrentUser"/> by a global
/// query filter, so another user's row is indistinguishable from a missing row.
/// </summary>
public interface IAppDbContext
{
    /// <summary>Budget style presets (system seed).</summary>
    DbSet<BudgetStyle> BudgetStyles { get; }

    /// <summary>Per-user budget settings.</summary>
    DbSet<BudgetProfile> BudgetProfiles { get; }

    /// <summary>Provider connections.</summary>
    DbSet<Connection> Connections { get; }

    /// <summary>Accounts.</summary>
    DbSet<Account> Accounts { get; }

    /// <summary>Daily account balances.</summary>
    DbSet<AccountBalanceSnapshot> AccountBalanceSnapshots { get; }

    /// <summary>Per-user categories.</summary>
    DbSet<Category> Categories { get; }

    /// <summary>Transactions.</summary>
    DbSet<Transaction> Transactions { get; }

    /// <summary>Categorization rules.</summary>
    DbSet<CategorizationRule> CategorizationRules { get; }

    /// <summary>Recurring items.</summary>
    DbSet<RecurringItem> RecurringItems { get; }

    /// <summary>Budget months.</summary>
    DbSet<BudgetMonth> BudgetMonths { get; }

    /// <summary>Category budget lines.</summary>
    DbSet<CategoryBudget> CategoryBudgets { get; }

    /// <summary>Sinking funds.</summary>
    DbSet<SinkingFund> SinkingFunds { get; }

    /// <summary>Savings goals.</summary>
    DbSet<SavingsGoal> SavingsGoals { get; }

    /// <summary>Goal contributions.</summary>
    DbSet<GoalContribution> GoalContributions { get; }

    /// <summary>Spending limits.</summary>
    DbSet<SpendingLimit> SpendingLimits { get; }

    /// <summary>Security audit events.</summary>
    DbSet<AuditEvent> AuditEvents { get; }

    /// <summary>Category templates (system seed).</summary>
    DbSet<CategoryTemplate> CategoryTemplates { get; }

    /// <summary>Provider category map (system seed).</summary>
    DbSet<ProviderCategoryMapping> ProviderCategoryMappings { get; }

    /// <summary>Inbound webhooks.</summary>
    DbSet<WebhookEvent> WebhookEvents { get; }

    /// <summary>Background job runs.</summary>
    DbSet<JobRun> JobRuns { get; }

    /// <summary>Idempotency keys (EVO-002).</summary>
    DbSet<IdempotencyKey> IdempotencyKeys { get; }

    /// <summary>Persists pending changes.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The number of rows written.</returns>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
