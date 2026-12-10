using Headroom.Domain.Entities;
using Headroom.Infrastructure.Persistence.Conventions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Headroom.Infrastructure.Persistence.Configurations;

/// <summary><c>recurring_items</c> (BLU-002 §3.10).</summary>
internal sealed class RecurringItemConfiguration : IEntityTypeConfiguration<RecurringItem>
{
    public void Configure(EntityTypeBuilder<RecurringItem> builder)
    {
        builder.ToTable("recurring_items", t =>
        {
            t.HasCheckConstraint("ck_recurring_items_expected_amount", "expected_amount > 0");
            t.HasCheckConstraint("ck_recurring_items_tolerance", "amount_tolerance_pct BETWEEN 0 AND 50");
        });
        builder.HasKey(e => e.Id);
        builder.OwnedByUser();
        builder.HasOne<Category>().WithMany().HasForeignKey(e => e.CategoryId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne<Account>().WithMany().HasForeignKey(e => e.AccountId).OnDelete(DeleteBehavior.SetNull);
        builder.Property(e => e.AmountTolerancePct).HasDbDefault("10");
        builder.Property(e => e.Status).HasDbDefault("'suggested'");
        builder.HasTimestamps();

        builder.HasIndex(e => new { e.UserId, e.Status }).HasDatabaseName("ix_recurring_user_status");
        builder.HasIndex(e => new { e.UserId, e.Direction, e.MerchantKey, e.Cadence })
            .IsUnique()
            .HasFilter("source = 'detected' AND merchant_key IS NOT NULL")
            .HasDatabaseName("ux_recurring_detected");
    }
}
