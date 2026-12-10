using Headroom.Domain.Entities;
using Headroom.Infrastructure.Persistence.Conventions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Headroom.Infrastructure.Persistence.Configurations;

/// <summary><c>connections</c> (BLU-002 §3.4).</summary>
internal sealed class ConnectionConfiguration : IEntityTypeConfiguration<Connection>
{
    public void Configure(EntityTypeBuilder<Connection> builder)
    {
        builder.ToTable("connections");
        builder.HasKey(e => e.Id);
        builder.OwnedByUser();
        builder.Property(e => e.Status).HasDbDefault("'active'");
        builder.HasTimestamps();

        // Prevents duplicate Items, which burn Plaid Trial slots (RES-001 §1).
        builder.HasIndex(e => new { e.Provider, e.Environment, e.ExternalItemId })
            .IsUnique()
            .HasFilter("external_item_id IS NOT NULL")
            .HasDatabaseName("ux_connections_item");
        builder.HasIndex(e => new { e.UserId, e.Provider, e.Environment, e.InstitutionId })
            .IsUnique()
            .HasFilter("status <> 'disconnected' AND institution_id IS NOT NULL")
            .HasDatabaseName("ux_connections_user_institution");
        builder.HasIndex(e => e.UserId).HasDatabaseName("ix_connections_user");
    }
}
