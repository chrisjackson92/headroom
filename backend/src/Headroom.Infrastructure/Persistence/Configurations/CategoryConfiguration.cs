using Headroom.Domain.Entities;
using Headroom.Infrastructure.Persistence.Conventions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Headroom.Infrastructure.Persistence.Configurations;

/// <summary>
/// <c>categories</c> (BLU-002 §3.7). The expression index <c>ux_categories_name</c> on
/// <c>lower(name)</c> cannot be modelled in EF and is created with raw SQL in the initial migration.
/// </summary>
internal sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("categories", t =>
        {
            t.HasCheckConstraint("ck_categories_shape", Checks.CategoryShape("parent_id"));
            t.HasCheckConstraint("ck_categories_name", "char_length(name) <= 60");
        });
        builder.HasKey(e => e.Id);
        builder.OwnedByUser();
        builder.HasOne<Category>().WithMany().HasForeignKey(e => e.ParentId).OnDelete(DeleteBehavior.Cascade);
        builder.Property(e => e.IsArchived).HasDbDefault(SqlDefaults.False);
        builder.Property(e => e.SortOrder).HasDbDefault(SqlDefaults.Zero);
        builder.HasTimestamps();

        builder.HasIndex(e => new { e.UserId, e.TemplateCode })
            .IsUnique()
            .HasFilter("template_code IS NOT NULL")
            .HasDatabaseName("ux_categories_template");
    }
}
