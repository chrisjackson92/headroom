using Headroom.Domain.Entities;
using Headroom.Infrastructure.Persistence.Conventions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Headroom.Infrastructure.Persistence.Configurations;

/// <summary><c>account_balance_snapshots</c> (BLU-002 §3.6).</summary>
internal sealed class AccountBalanceSnapshotConfiguration : IEntityTypeConfiguration<AccountBalanceSnapshot>
{
    public void Configure(EntityTypeBuilder<AccountBalanceSnapshot> builder)
    {
        builder.ToTable("account_balance_snapshots");
        builder.HasKey(e => new { e.AccountId, e.SnapshotDate });
        builder.HasOne<Account>().WithMany().HasForeignKey(e => e.AccountId).OnDelete(DeleteBehavior.Cascade);
        builder.OwnedByUser();
        builder.Property(e => e.CreatedAt).HasDbDefault(SqlDefaults.Now);
        builder.HasIndex(e => new { e.UserId, e.SnapshotDate }).HasDatabaseName("ix_snapshots_user_date");
    }
}
