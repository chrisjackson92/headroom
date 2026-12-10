using Headroom.Domain.Entities;
using Headroom.Infrastructure.Persistence.Conventions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Headroom.Infrastructure.Persistence.Configurations;

/// <summary><c>accounts</c> (BLU-002 §3.5).</summary>
internal sealed class AccountConfiguration : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> builder)
    {
        builder.ToTable("accounts", t => t.HasCheckConstraint("ck_accounts_mask", "char_length(mask) <= 4"));
        builder.HasKey(e => e.Id);
        builder.OwnedByUser();
        builder.HasOne<Connection>().WithMany().HasForeignKey(e => e.ConnectionId).OnDelete(DeleteBehavior.SetNull);
        builder.Property(e => e.Currency).HasColumnType(SqlDefaults.CurrencyType).HasDbDefault(SqlDefaults.Usd);
        builder.Property(e => e.IncludeInNetWorth).HasDbDefault(SqlDefaults.True);
        builder.Property(e => e.IncludeInBudget).HasDbDefault(SqlDefaults.True);
        builder.Property(e => e.IsHidden).HasDbDefault(SqlDefaults.False);
        builder.HasTimestamps();

        builder.HasIndex(e => new { e.ConnectionId, e.ExternalAccountId })
            .IsUnique()
            .HasFilter("connection_id IS NOT NULL")
            .HasDatabaseName("ux_accounts_external");
        builder.HasIndex(e => e.UserId).HasDatabaseName("ix_accounts_user");
    }
}
