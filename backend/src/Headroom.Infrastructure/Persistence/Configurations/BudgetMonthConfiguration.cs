using Headroom.Domain.Entities;
using Headroom.Infrastructure.Persistence.Conventions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Headroom.Infrastructure.Persistence.Configurations;

/// <summary><c>budget_months</c> (BLU-002 §3.11).</summary>
internal sealed class BudgetMonthConfiguration : IEntityTypeConfiguration<BudgetMonth>
{
    public void Configure(EntityTypeBuilder<BudgetMonth> builder)
    {
        builder.ToTable("budget_months", t => t.HasCheckConstraint("ck_budget_months_first_day", "EXTRACT(DAY FROM month) = 1"));
        builder.HasKey(e => e.Id);
        builder.OwnedByUser();
        builder.Property(e => e.Status).HasDbDefault("'open'");
        builder.HasTimestamps();

        builder.HasIndex(e => new { e.UserId, e.Month }).IsUnique().HasDatabaseName("ux_budget_months");
    }
}
