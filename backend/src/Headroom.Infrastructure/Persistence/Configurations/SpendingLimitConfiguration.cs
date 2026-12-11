using Headroom.Domain.Entities;
using Headroom.Infrastructure.Persistence.Conventions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Headroom.Infrastructure.Persistence.Configurations;

/// <summary><c>spending_limits</c> (BLU-002 §3.16). No indexes are listed for this table.</summary>
internal sealed class SpendingLimitConfiguration : IEntityTypeConfiguration<SpendingLimit>
{
    public void Configure(EntityTypeBuilder<SpendingLimit> builder)
    {
        builder.ToTable("spending_limits", t => t.HasCheckConstraint("ck_spending_limits_cap_amount", "cap_amount > 0"));
        builder.HasKey(e => e.Id);
        builder.OwnedByUser();
        builder.HasOne<Category>().WithMany().HasForeignKey(e => e.CategoryId).OnDelete(DeleteBehavior.Cascade);
        builder.Property(e => e.IsActive).HasDbDefault(SqlDefaults.True);
        builder.HasTimestamps();
    }
}
