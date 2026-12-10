using Headroom.Domain.Entities;
using Headroom.Infrastructure.Persistence.Conventions;
using Headroom.Infrastructure.Persistence.Seed;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Headroom.Infrastructure.Persistence.Configurations;

/// <summary><c>category_templates</c> (BLU-002 §3.18), seeded per BLU-002-SD §2.2.</summary>
internal sealed class CategoryTemplateConfiguration : IEntityTypeConfiguration<CategoryTemplate>
{
    public void Configure(EntityTypeBuilder<CategoryTemplate> builder)
    {
        builder.ToTable("category_templates", t => t.HasCheckConstraint("ck_category_templates_shape", Checks.CategoryShape("parent_code")));
        builder.HasKey(e => e.Code);
        builder.HasOne<CategoryTemplate>().WithMany().HasForeignKey(e => e.ParentCode).OnDelete(DeleteBehavior.NoAction);
        builder.HasData(ReferenceData.CategoryTemplates);
    }
}

/// <summary><c>provider_category_map</c> (BLU-002 §3.18), seeded per BLU-002-SD §2.3.</summary>
internal sealed class ProviderCategoryMappingConfiguration : IEntityTypeConfiguration<ProviderCategoryMapping>
{
    public void Configure(EntityTypeBuilder<ProviderCategoryMapping> builder)
    {
        builder.ToTable("provider_category_map");
        builder.HasKey(e => new { e.Provider, e.ProviderCategory });
        builder.HasOne<CategoryTemplate>().WithMany().HasForeignKey(e => e.TemplateCode).OnDelete(DeleteBehavior.NoAction);
        builder.HasData(ReferenceData.PlaidCategoryMap);
    }
}

/// <summary><c>webhook_events</c> (BLU-002 §3.18).</summary>
internal sealed class WebhookEventConfiguration : IEntityTypeConfiguration<WebhookEvent>
{
    public void Configure(EntityTypeBuilder<WebhookEvent> builder)
    {
        builder.ToTable("webhook_events");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Payload).HasColumnType(SqlDefaults.Jsonb);
        builder.HasIndex(e => new { e.Provider, e.DedupeKey }).IsUnique().HasDatabaseName("ux_webhook_events_dedupe");
    }
}

/// <summary><c>job_runs</c> (BLU-002 §3.18).</summary>
internal sealed class JobRunConfiguration : IEntityTypeConfiguration<JobRun>
{
    public void Configure(EntityTypeBuilder<JobRun> builder)
    {
        builder.ToTable("job_runs");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Detail).HasColumnType(SqlDefaults.Jsonb);
        builder.HasIndex(e => new { e.JobName, e.StartedAt })
            .IsDescending(false, true)
            .HasDatabaseName("ix_job_runs_name_started");
    }
}

/// <summary><c>idempotency_keys</c> (BLU-002 §3.18, EVO-002).</summary>
internal sealed class IdempotencyKeyConfiguration : IEntityTypeConfiguration<IdempotencyKey>
{
    public void Configure(EntityTypeBuilder<IdempotencyKey> builder)
    {
        builder.ToTable("idempotency_keys");
        builder.HasKey(e => new { e.UserId, e.Key });
        builder.OwnedByUser();
        builder.Property(e => e.ResponseBody).HasColumnType(SqlDefaults.Jsonb);
        builder.Property(e => e.CreatedAt).HasDbDefault(SqlDefaults.Now);
    }
}
