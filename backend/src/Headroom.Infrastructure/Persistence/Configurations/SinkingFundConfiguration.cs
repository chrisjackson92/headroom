using Headroom.Domain.Entities;
using Headroom.Infrastructure.Persistence.Conventions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Headroom.Infrastructure.Persistence.Configurations;

/// <summary><c>sinking_funds</c> (BLU-002 §3.13).</summary>
internal sealed class SinkingFundConfiguration : IEntityTypeConfiguration<SinkingFund>
{
    public void Configure(EntityTypeBuilder<SinkingFund> builder)
    {
        builder.ToTable("sinking_funds", t => t.HasCheckConstraint("ck_sinking_funds_target_amount", "target_amount > 0"));
        builder.HasKey(e => e.Id);
        builder.OwnedByUser();
        builder.HasOne<Category>().WithMany().HasForeignKey(e => e.CategoryId).OnDelete(DeleteBehavior.Cascade);
        builder.Property(e => e.Recurrence).HasDbDefault("'none'");
        builder.HasTimestamps();

        builder.HasIndex(e => e.CategoryId).IsUnique().HasDatabaseName("ux_sinking_funds_category");
    }
}
