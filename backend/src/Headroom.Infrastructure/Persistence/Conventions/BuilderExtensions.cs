using Headroom.Domain.Common;
using Headroom.Infrastructure.Persistence.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Headroom.Infrastructure.Persistence.Conventions;

/// <summary>Small fluent helpers that keep the per-table configurations close to the BLU-002 text.</summary>
public static class BuilderExtensions
{
    /// <summary>
    /// Declares a database <c>DEFAULT</c> while EF always sends the CLR value. The CLR initializer must equal
    /// the default. This avoids the EF sentinel trap where an explicit <c>false</c> or <c>0</c> would be
    /// skipped and replaced by a non-zero database default.
    /// </summary>
    /// <typeparam name="TProperty">Property type.</typeparam>
    /// <param name="property">Property builder.</param>
    /// <param name="sql">Default expression, e.g. <c>now()</c> or <c>'USD'</c>.</param>
    /// <returns>The builder.</returns>
    public static PropertyBuilder<TProperty> HasDbDefault<TProperty>(this PropertyBuilder<TProperty> property, string sql)
    {
        ArgumentNullException.ThrowIfNull(property);
        return property.HasDefaultValueSql(sql).ValueGeneratedNever();
    }

    /// <summary>Adds <c>user_id NOT NULL FK → users ON DELETE CASCADE</c> (BLU-002 §3, every user-owned table).</summary>
    /// <typeparam name="TEntity">User-owned entity.</typeparam>
    /// <param name="builder">Entity builder.</param>
    /// <returns>The builder.</returns>
    public static EntityTypeBuilder<TEntity> OwnedByUser<TEntity>(this EntityTypeBuilder<TEntity> builder)
        where TEntity : class, IUserOwned
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.HasOne<User>().WithMany().HasForeignKey(nameof(IUserOwned.UserId)).OnDelete(DeleteBehavior.Cascade);
        return builder;
    }

    /// <summary>Adds <c>created_at</c>/<c>updated_at TIMESTAMPTZ NOT NULL DEFAULT now()</c> (BLU-002 §3 [ts]).</summary>
    /// <typeparam name="TEntity">Entity with timestamps.</typeparam>
    /// <param name="builder">Entity builder.</param>
    /// <returns>The builder.</returns>
    public static EntityTypeBuilder<TEntity> HasTimestamps<TEntity>(this EntityTypeBuilder<TEntity> builder)
        where TEntity : class, IHasTimestamps
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.Property(e => e.CreatedAt).HasDbDefault(SqlDefaults.Now);
        builder.Property(e => e.UpdatedAt).HasDbDefault(SqlDefaults.Now);
        return builder;
    }
}

/// <summary>SQL fragments shared by the configurations.</summary>
public static class SqlDefaults
{
    /// <summary>Current transaction timestamp.</summary>
    public const string Now = "now()";

    /// <summary>Boolean false.</summary>
    public const string False = "false";

    /// <summary>Boolean true.</summary>
    public const string True = "true";

    /// <summary>Numeric zero.</summary>
    public const string Zero = "0";

    /// <summary>US dollars.</summary>
    public const string Usd = "'USD'";

    /// <summary>ISO 4217 currency column type.</summary>
    public const string CurrencyType = "character(3)";

    /// <summary>JSON column type.</summary>
    public const string Jsonb = "jsonb";

    /// <summary>UUID fallback default (BLU-002 §1.1).</summary>
    public const string RandomUuid = "gen_random_uuid()";
}
