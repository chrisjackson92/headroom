using Headroom.Domain.Entities;
using Headroom.Infrastructure.Persistence.Conventions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Headroom.Infrastructure.Persistence.Configurations;

/// <summary><c>goal_contributions</c> (BLU-002 §3.15).</summary>
internal sealed class GoalContributionConfiguration : IEntityTypeConfiguration<GoalContribution>
{
    public void Configure(EntityTypeBuilder<GoalContribution> builder)
    {
        builder.ToTable("goal_contributions", t => t.HasCheckConstraint("ck_goal_contributions_amount", "amount <> 0"));
        builder.HasKey(e => e.Id);
        builder.OwnedByUser();
        builder.HasOne<SavingsGoal>().WithMany().HasForeignKey(e => e.GoalId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Transaction>().WithMany().HasForeignKey(e => e.TransactionId).OnDelete(DeleteBehavior.SetNull);
        builder.Property(e => e.CreatedAt).HasDbDefault(SqlDefaults.Now);

        builder.HasIndex(e => new { e.GoalId, e.ContributionDate }).HasDatabaseName("ix_contrib_goal_date");
    }
}
