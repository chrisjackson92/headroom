using Headroom.Domain.Entities;
using Headroom.Infrastructure.Persistence.Conventions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Headroom.Infrastructure.Persistence.Configurations;

/// <summary><c>transactions</c> (BLU-002 §3.8). Amount: inflow +, outflow −, never zero.</summary>
internal sealed class TransactionConfiguration : IEntityTypeConfiguration<Transaction>
{
    public void Configure(EntityTypeBuilder<Transaction> builder)
    {
        builder.ToTable("transactions", t =>
        {
            t.HasCheckConstraint("ck_transactions_amount", "amount <> 0");
            t.HasCheckConstraint("ck_transactions_notes", "char_length(notes) <= 500");
        });
        builder.HasKey(e => e.Id);
        builder.OwnedByUser();
        builder.HasOne<Account>().WithMany().HasForeignKey(e => e.AccountId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Category>().WithMany().HasForeignKey(e => e.CategoryId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne<RecurringItem>().WithMany().HasForeignKey(e => e.RecurringItemId).OnDelete(DeleteBehavior.SetNull);
        builder.Property(e => e.IsPending).HasDbDefault(SqlDefaults.False);
        builder.Property(e => e.Currency).HasColumnType(SqlDefaults.CurrencyType).HasDbDefault(SqlDefaults.Usd);
        builder.Property(e => e.CategorySource).HasDbDefault("'none'");
        builder.Property(e => e.IsExcluded).HasDbDefault(SqlDefaults.False);
        builder.HasTimestamps();

        builder.HasIndex(e => new { e.AccountId, e.ExternalTransactionId })
            .IsUnique()
            .HasFilter("external_transaction_id IS NOT NULL")
            .HasDatabaseName("ux_tx_external");
        builder.HasIndex(e => new { e.AccountId, e.ImportHash })
            .IsUnique()
            .HasFilter("import_hash IS NOT NULL")
            .HasDatabaseName("ux_tx_import");
        builder.HasIndex(e => new { e.UserId, e.PostedDate })
            .IsDescending(false, true)
            .HasDatabaseName("ix_tx_user_date");
        builder.HasIndex(e => new { e.UserId, e.CategoryId, e.PostedDate }).HasDatabaseName("ix_tx_user_category_date");
        builder.HasIndex(e => new { e.AccountId, e.PostedDate })
            .IsDescending(false, true)
            .HasDatabaseName("ix_tx_account_date");
        builder.HasIndex(e => new { e.UserId, e.MerchantKey })
            .HasFilter("merchant_key IS NOT NULL")
            .HasDatabaseName("ix_tx_user_merchant");
    }
}
