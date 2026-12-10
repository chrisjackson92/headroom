using Headroom.Domain.Entities;
using Headroom.Infrastructure.Persistence.Conventions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Headroom.Infrastructure.Persistence.Configurations;

/// <summary><c>category_budgets</c> (BLU-002 §3.12).</summary>
internal sealed class CategoryBudgetConfiguration : IEntityTypeConfiguration<CategoryBudget>
{
    public void Configure(EntityTypeBuilder<CategoryBudget> builder)
    {
        builder.ToTable("category_budgets", t => t.HasCheckConstraint("ck_category_budgets_planned_amount", "planned_amount >= 0"));
        builder.HasKey(e => e.Id);
        builder.OwnedByUser();
        builder.HasOne<BudgetMonth>().WithMany().HasForeignKey(e => e.BudgetMonthId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Category>().WithMany().HasForeignKey(e => e.CategoryId).OnDelete(DeleteBehavior.Cascade);
        builder.Property(e => e.RolloverMode).HasDbDefault("'none'");
        builder.Property(e => e.CarryIn).HasDbDefault(SqlDefaults.Zero);
        builder.HasTimestamps();

        builder.HasIndex(e => new { e.BudgetMonthId, e.CategoryId }).IsUnique().HasDatabaseName("ux_category_budgets");
    }
}
