using Headroom.Domain.Entities;
using Headroom.Infrastructure.Persistence.Conventions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Headroom.Infrastructure.Persistence.Configurations;

/// <summary><c>categorization_rules</c> (BLU-002 §3.9).</summary>
internal sealed class CategorizationRuleConfiguration : IEntityTypeConfiguration<CategorizationRule>
{
    public void Configure(EntityTypeBuilder<CategorizationRule> builder)
    {
        builder.ToTable("categorization_rules", t =>
        {
            t.HasCheckConstraint("ck_categorization_rules_match_value", "char_length(match_value) BETWEEN 1 AND 100");
            t.HasCheckConstraint(
                "ck_categorization_rules_amount_range",
                "amount_min IS NULL OR amount_max IS NULL OR amount_min <= amount_max");
        });
        builder.HasKey(e => e.Id);
        builder.OwnedByUser();
        builder.HasOne<Account>().WithMany().HasForeignKey(e => e.AccountId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Category>().WithMany().HasForeignKey(e => e.CategoryId).OnDelete(DeleteBehavior.Cascade);
        builder.Property(e => e.IsActive).HasDbDefault(SqlDefaults.True);
        builder.HasTimestamps();

        builder.HasIndex(e => new { e.UserId, e.Priority })
            .HasFilter("is_active")
            .HasDatabaseName("ix_rules_user_priority");
    }
}
