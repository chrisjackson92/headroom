using Headroom.Domain.Entities;
using Headroom.Infrastructure.Persistence.Conventions;
using Headroom.Infrastructure.Persistence.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Headroom.Infrastructure.Persistence.Configurations;

/// <summary><c>audit_events</c> (BLU-002 §3.17). <c>user_id</c> is nullable and SET NULL on user deletion.</summary>
internal sealed class AuditEventConfiguration : IEntityTypeConfiguration<AuditEvent>
{
    public void Configure(EntityTypeBuilder<AuditEvent> builder)
    {
        builder.ToTable("audit_events", t =>
        {
            t.HasCheckConstraint("ck_audit_events_attempted_email", "char_length(attempted_email) <= 256");
            t.HasCheckConstraint("ck_audit_events_user_agent", "char_length(user_agent) <= 256");
        });
        builder.HasKey(e => e.Id);
        builder.HasOne<User>().WithMany().HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.SetNull);
        builder.Property(e => e.Detail).HasColumnType(SqlDefaults.Jsonb);
        builder.Property(e => e.CreatedAt).HasDbDefault(SqlDefaults.Now);

        builder.HasIndex(e => new { e.UserId, e.CreatedAt })
            .IsDescending(false, true)
            .HasDatabaseName("ix_audit_user_time");
        builder.HasIndex(e => new { e.IpAddress, e.CreatedAt })
            .IsDescending(false, true)
            .HasFilter("event_type = 'login_attempt'")
            .HasDatabaseName("ix_audit_ip_time");
        builder.HasIndex(e => new { e.AttemptedEmail, e.CreatedAt })
            .IsDescending(false, true)
            .HasFilter("event_type = 'login_attempt'")
            .HasDatabaseName("ix_audit_email_time");
    }
}
