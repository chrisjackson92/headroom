using Headroom.Domain.Entities;
using Headroom.Infrastructure.Persistence.Conventions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Headroom.Infrastructure.Persistence.Configurations;

/// <summary><c>budget_profiles</c>, 1:1 with the user (BLU-002 §3.3).</summary>
internal sealed class BudgetProfileConfiguration : IEntityTypeConfiguration<BudgetProfile>
{
    public void Configure(EntityTypeBuilder<BudgetProfile> builder)
    {
        builder.ToTable("budget_profiles", t =>
        {
            t.HasCheckConstraint("ck_budget_profiles_pct_range", Checks.PercentRange);
            t.HasCheckConstraint("ck_budget_profiles_pct_sum", Checks.PercentSum);
            t.HasCheckConstraint("ck_budget_profiles_manual_income", "manual_monthly_income >= 0");
            t.HasCheckConstraint(
                "ck_budget_profiles_manual_income_required",
                "income_mode <> 'manual' OR manual_monthly_income IS NOT NULL");
            t.HasCheckConstraint("ck_budget_profiles_safety_buffer", "safety_buffer >= 0");
            t.HasCheckConstraint("ck_budget_profiles_lookahead", "income_lookahead_days BETWEEN 0 AND 7");
        });
        builder.HasKey(e => e.UserId);
        builder.OwnedByUser();
        builder.HasOne<BudgetStyle>().WithMany().HasForeignKey(e => e.BudgetStyleId).OnDelete(DeleteBehavior.NoAction);
        builder.Property(e => e.IncomeMode).HasDbDefault("'recurring'");
        builder.Property(e => e.SafetyBuffer).HasDbDefault(SqlDefaults.Zero);
        builder.Property(e => e.IncomeLookaheadDays).HasDbDefault(SqlDefaults.Zero);
        builder.HasTimestamps();
    }
}
