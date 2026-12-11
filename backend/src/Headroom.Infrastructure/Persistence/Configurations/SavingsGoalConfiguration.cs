using Headroom.Domain.Entities;
using Headroom.Infrastructure.Persistence.Conventions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Headroom.Infrastructure.Persistence.Configurations;

/// <summary><c>savings_goals</c> (BLU-002 §3.14).</summary>
internal sealed class SavingsGoalConfiguration : IEntityTypeConfiguration<SavingsGoal>
{
    public void Configure(EntityTypeBuilder<SavingsGoal> builder)
    {
        builder.ToTable("savings_goals", t =>
        {
            t.HasCheckConstraint("ck_savings_goals_name", "char_length(name) <= 80");
            t.HasCheckConstraint("ck_savings_goals_target_amount", "target_amount > 0");
            t.HasCheckConstraint("ck_savings_goals_planned_contribution", "planned_monthly_contribution >= 0");
            t.HasCheckConstraint("ck_goal_link", "progress_mode <> 'account_balance' OR linked_account_id IS NOT NULL");
            t.HasCheckConstraint("ck_goal_plan", "target_date IS NOT NULL OR planned_monthly_contribution IS NOT NULL");
        });
        builder.HasKey(e => e.Id);
        builder.OwnedByUser();
        builder.HasOne<Account>().WithMany().HasForeignKey(e => e.LinkedAccountId).OnDelete(DeleteBehavior.SetNull);
        builder.Property(e => e.BaselineAmount).HasDbDefault(SqlDefaults.Zero);
        builder.Property(e => e.Status).HasDbDefault("'active'");
        builder.Property(e => e.IsEmergencyFund).HasDbDefault(SqlDefaults.False);
        builder.HasTimestamps();

        builder.HasIndex(e => new { e.UserId, e.Status }).HasDatabaseName("ix_goals_user_status");
    }
}
