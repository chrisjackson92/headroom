// SECURITY-CRITICAL: requires independent review
// Owns the per-user global query filter (BLU-002 §1.1, BLU-003 §4.4, GOV-003 §11). Reading guide:
//   OnModelCreating → Identity renames → per-table configurations → enum TEXT+CHECK conventions
//   → UUID v7 keys → ApplyUserScopeFilters (the isolation boundary).
// Failure mode if this file regresses: one user's financial data becomes readable by another.
// The isolation tests in Headroom.Application.Tests/Persistence/IsolationTests cover every user-owned entity.
using System.Linq.Expressions;
using Headroom.Application.Abstractions;
using Headroom.Domain.Common;
using Headroom.Domain.Entities;
using Headroom.Infrastructure.Persistence.Configurations;
using Headroom.Infrastructure.Persistence.Conventions;
using Headroom.Infrastructure.Persistence.Identity;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Headroom.Infrastructure.Persistence;

/// <summary>The EF Core context for the whole <c>headroom</c> database (BLU-002).</summary>
/// <param name="options">Context options.</param>
/// <param name="currentUser">Source of the user ID for the global query filter.</param>
public sealed class AppDbContext(DbContextOptions<AppDbContext> options, ICurrentUser currentUser)
    : IdentityDbContext<User, Role, Guid>(options), IAppDbContext, IDataProtectionKeyContext
{
    /// <inheritdoc />
    public DbSet<BudgetStyle> BudgetStyles => Set<BudgetStyle>();

    /// <inheritdoc />
    public DbSet<BudgetProfile> BudgetProfiles => Set<BudgetProfile>();

    /// <inheritdoc />
    public DbSet<Connection> Connections => Set<Connection>();

    /// <inheritdoc />
    public DbSet<Account> Accounts => Set<Account>();

    /// <inheritdoc />
    public DbSet<AccountBalanceSnapshot> AccountBalanceSnapshots => Set<AccountBalanceSnapshot>();

    /// <inheritdoc />
    public DbSet<Category> Categories => Set<Category>();

    /// <inheritdoc />
    public DbSet<Transaction> Transactions => Set<Transaction>();

    /// <inheritdoc />
    public DbSet<CategorizationRule> CategorizationRules => Set<CategorizationRule>();

    /// <inheritdoc />
    public DbSet<RecurringItem> RecurringItems => Set<RecurringItem>();

    /// <inheritdoc />
    public DbSet<BudgetMonth> BudgetMonths => Set<BudgetMonth>();

    /// <inheritdoc />
    public DbSet<CategoryBudget> CategoryBudgets => Set<CategoryBudget>();

    /// <inheritdoc />
    public DbSet<SinkingFund> SinkingFunds => Set<SinkingFund>();

    /// <inheritdoc />
    public DbSet<SavingsGoal> SavingsGoals => Set<SavingsGoal>();

    /// <inheritdoc />
    public DbSet<GoalContribution> GoalContributions => Set<GoalContribution>();

    /// <inheritdoc />
    public DbSet<SpendingLimit> SpendingLimits => Set<SpendingLimit>();

    /// <inheritdoc />
    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();

    /// <inheritdoc />
    public DbSet<CategoryTemplate> CategoryTemplates => Set<CategoryTemplate>();

    /// <inheritdoc />
    public DbSet<ProviderCategoryMapping> ProviderCategoryMappings => Set<ProviderCategoryMapping>();

    /// <inheritdoc />
    public DbSet<WebhookEvent> WebhookEvents => Set<WebhookEvent>();

    /// <inheritdoc />
    public DbSet<JobRun> JobRuns => Set<JobRun>();

    /// <inheritdoc />
    public DbSet<IdempotencyKey> IdempotencyKeys => Set<IdempotencyKey>();

    /// <summary>ASP.NET Core Data Protection key ring (BLU-002 §3.18).</summary>
    public DbSet<Microsoft.AspNetCore.DataProtection.EntityFrameworkCore.DataProtectionKey> DataProtectionKeys =>
        Set<Microsoft.AspNetCore.DataProtection.EntityFrameworkCore.DataProtectionKey>();

    // Read by the query filters on every query. EF parameterizes context members, so each context
    // instance filters by its own user.
    private Guid? CurrentUserId => currentUser.UserId;

    /// <inheritdoc />
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // BLU-002 §4: "no speculative indexes". EF would otherwise add an index on every FK column.
        configurationBuilder.Conventions.Remove<ForeignKeyIndexConvention>();
        // BLU-002 §1.1: money is NUMERIC(14,2).
        configurationBuilder.Properties<decimal>().HavePrecision(14, 2);
    }

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        IdentityModel.Configure(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        ApplyEnumConventions(builder.Model);
        ApplyUuidV7Keys(builder.Model);
        ApplyUserScopeFilters(builder);
    }

    // Every enum column: TEXT with a converter and a CHECK listing exactly the stored values (BLU-002 §1.1).
    private static void ApplyEnumConventions(IMutableModel model)
    {
        foreach (var entityType in model.GetEntityTypes())
        {
            foreach (var property in entityType.GetProperties())
            {
                var enumType = Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType;
                if (!enumType.IsEnum)
                {
                    continue;
                }

                var converterType = typeof(EnumDbConverter<>).MakeGenericType(enumType);
                property.SetValueConverter((ValueConverter)Activator.CreateInstance(converterType)!);

                var column = EnumDbValues.ToSnakeCase(property.Name);
                var values = string.Join(", ", EnumDbValues.All(enumType).Select(v => $"'{v}'"));
                entityType.AddCheckConstraint($"ck_{entityType.GetTableName()}_{column}", $"{column} IN ({values})");
            }
        }
    }

    // Single-column Guid "Id" keys get app-side UUID v7 with a gen_random_uuid() fallback (BLU-002 §1.1).
    private static void ApplyUuidV7Keys(IMutableModel model)
    {
        foreach (var entityType in model.GetEntityTypes())
        {
            var key = entityType.FindPrimaryKey();
            if (key is not { Properties: [{ Name: "Id" } idProperty] } || idProperty.ClrType != typeof(Guid))
            {
                continue;
            }

            idProperty.ValueGenerated = ValueGenerated.OnAdd;
            idProperty.SetValueGeneratorFactory((_, _) => new UuidV7ValueGenerator());
            idProperty.SetDefaultValueSql(SqlDefaults.RandomUuid);
        }
    }

    // SECURITY-CRITICAL: the isolation boundary. Every IUserOwned entity, plus audit_events (nullable
    // user_id), is visible only when its user_id equals the current user. With no current user, nothing is.
    private void ApplyUserScopeFilters(ModelBuilder builder)
    {
        var context = Expression.Constant(this);
        var currentUserId = Expression.Property(context, nameof(CurrentUserId));
        var hasUser = Expression.NotEqual(currentUserId, Expression.Constant(null, typeof(Guid?)));

        var scopedTypes = builder.Model.GetEntityTypes()
            .Select(entityType => entityType.ClrType)
            .Where(clrType => typeof(IUserOwned).IsAssignableFrom(clrType) || clrType == typeof(AuditEvent))
            .ToList();
        foreach (var clrType in scopedTypes)
        {
            var row = Expression.Parameter(clrType, "e");
            var rowUserId = Expression.Convert(Expression.Property(row, nameof(IUserOwned.UserId)), typeof(Guid?));
            var body = Expression.AndAlso(hasUser, Expression.Equal(rowUserId, currentUserId));
            builder.Entity(clrType).HasQueryFilter(Expression.Lambda(body, row));
        }
    }
}
