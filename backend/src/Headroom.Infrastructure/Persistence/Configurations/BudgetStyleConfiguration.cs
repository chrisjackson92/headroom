using Headroom.Domain.Entities;
using Headroom.Infrastructure.Persistence.Conventions;
using Headroom.Infrastructure.Persistence.Seed;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Headroom.Infrastructure.Persistence.Configurations;

/// <summary><c>budget_styles</c> (BLU-002 §3.2), seeded per BLU-002-SD §2.1.</summary>
internal sealed class BudgetStyleConfiguration : IEntityTypeConfiguration<BudgetStyle>
{
    public void Configure(EntityTypeBuilder<BudgetStyle> builder)
    {
        builder.ToTable("budget_styles", t =>
        {
            t.HasCheckConstraint("ck_budget_styles_pct_range", Checks.PercentRange);
            t.HasCheckConstraint("ck_budget_styles_pct_sum", Checks.PercentSum);
        });
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();
        builder.Property(e => e.IsDefault).HasDbDefault(SqlDefaults.False);
        builder.HasIndex(e => e.Code).IsUnique().HasDatabaseName("ux_budget_styles_code");
        builder.HasIndex(e => e.IsDefault).IsUnique().HasFilter("is_default").HasDatabaseName("ux_budget_styles_default");
        builder.HasData(ReferenceData.BudgetStyles);
    }
}

/// <summary>CHECK expressions shared by more than one table.</summary>
internal static class Checks
{
    public const string PercentRange =
        "needs_pct BETWEEN 0 AND 100 AND wants_pct BETWEEN 0 AND 100 AND savings_pct BETWEEN 0 AND 100";

    public const string PercentSum = "needs_pct + wants_pct + savings_pct = 100";

    // BLU-002 §3.7 ck_categories_shape, reused by category_templates (§3.18 "same shape constraint").
    public static string CategoryShape(string parentColumn) =>
        $"({parentColumn} IS NULL AND kind IS NULL AND bucket IS NULL)"
        + $" OR ({parentColumn} IS NOT NULL AND kind IN ('income','transfer') AND bucket IS NULL)"
        + $" OR ({parentColumn} IS NOT NULL AND kind IN ('fixed','flexible','sinking') AND bucket IS NOT NULL)";
}
