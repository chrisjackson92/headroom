using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Headroom.Infrastructure.Persistence;

/// <summary>Npgsql provider settings shared by the runtime and design-time contexts.</summary>
public static class PersistenceSetup
{
    /// <summary>Applies the provider, snake_case naming and migrations assembly.</summary>
    /// <param name="options">Options builder.</param>
    /// <param name="connectionString">PostgreSQL connection string.</param>
    public static void ConfigureNpgsql(DbContextOptionsBuilder options, string connectionString)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        options
            .UseNpgsql(connectionString, npgsql => npgsql.MigrationsAssembly(typeof(AppDbContext).Assembly.GetName().Name))
            .UseSnakeCaseNamingConvention();
    }

    /// <summary>
    /// Returns a copy of <paramref name="connectionString"/> with pooling disabled, for connections whose
    /// session state (advisory locks) must end when the connection closes.
    /// </summary>
    /// <param name="connectionString">PostgreSQL connection string.</param>
    /// <returns>Non-pooled connection string.</returns>
    public static string WithoutPooling(string connectionString) =>
        new NpgsqlConnectionStringBuilder(connectionString) { Pooling = false }.ConnectionString;
}
