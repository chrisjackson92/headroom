using Headroom.Infrastructure.Persistence.Conventions;
using Headroom.Infrastructure.Persistence.Identity;
using Headroom.Infrastructure.Persistence.Seed;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Headroom.Infrastructure.Persistence.Configurations;

/// <summary>
/// Renames the ASP.NET Core Identity tables and adds the Headroom user columns (BLU-002 §3.1). Runs after
/// <c>IdentityDbContext.OnModelCreating</c>, which declares the Identity defaults this method overrides.
/// </summary>
internal static class IdentityModel
{
    public static void Configure(ModelBuilder builder)
    {
        builder.Entity<User>(b =>
        {
            b.ToTable("users", t => t.HasCheckConstraint("ck_users_display_name", "char_length(display_name) <= 80"));
            b.Property(u => u.TimeZone).HasDbDefault($"'{User.DefaultTimeZone}'");
            b.Property(u => u.IsDemo).HasDbDefault(SqlDefaults.False);
            b.Property(u => u.RealLinkingEnabled).HasDbDefault(SqlDefaults.False);
            b.Property(u => u.LockoutCount).HasDbDefault(SqlDefaults.Zero);
            b.HasTimestamps();

            // BLU-002 §3.1: normalized_user_name and normalized_email are both unique.
            b.HasIndex(u => u.NormalizedUserName).IsUnique().HasDatabaseName("ux_users_normalized_user_name");
            b.HasIndex(u => u.NormalizedEmail).IsUnique().HasDatabaseName("ux_users_normalized_email");
        });

        builder.Entity<Role>(b =>
        {
            b.ToTable("roles");
            b.HasIndex(r => r.NormalizedName).IsUnique().HasDatabaseName("ux_roles_normalized_name");
            b.HasData(ReferenceData.AdminRole);
        });

        // Identity's standard foreign-key indexes, kept explicitly because the global ForeignKeyIndexConvention
        // is removed (BLU-002 §4: no index without a named query; Identity's own lookups are that query).
        builder.Entity<IdentityUserRole<Guid>>(b =>
        {
            b.ToTable("user_roles");
            b.HasIndex(r => r.RoleId).HasDatabaseName("ix_user_roles_role_id");
        });
        builder.Entity<IdentityUserClaim<Guid>>(b =>
        {
            b.ToTable("user_claims");
            b.HasIndex(c => c.UserId).HasDatabaseName("ix_user_claims_user_id");
        });
        builder.Entity<IdentityUserLogin<Guid>>(b =>
        {
            b.ToTable("user_logins");
            b.HasIndex(l => l.UserId).HasDatabaseName("ix_user_logins_user_id");
        });
        builder.Entity<IdentityRoleClaim<Guid>>(b =>
        {
            b.ToTable("role_claims");
            b.HasIndex(c => c.RoleId).HasDatabaseName("ix_role_claims_role_id");
        });
        builder.Entity<IdentityUserToken<Guid>>(b => b.ToTable("user_tokens"));
    }
}
