using Headroom.Application.Abstractions;
using Headroom.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(Headroom.Application.Tests.TestSupport.PostgresFixture))]

namespace Headroom.Application.Tests.TestSupport;

/// <summary>
/// One PostgreSQL 16 container per test run (GOV-002: no in-memory provider). <see cref="ConnectionString"/>
/// points at a database with every migration applied; tests that need a pristine database create their own.
/// </summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:16").Build();

    /// <summary>Connection string of the shared, migrated database.</summary>
    public string ConnectionString { get; private set; } = string.Empty;

    /// <inheritdoc />
    public async ValueTask InitializeAsync()
    {
        await _container.StartAsync();
        ConnectionString = await CreateDatabaseAsync("headroom_shared", migrate: true);
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync() => _container.DisposeAsync();

    /// <summary>Creates an empty database, optionally applying all migrations.</summary>
    /// <param name="name">Database name (letters, digits, underscore).</param>
    /// <param name="migrate">Apply migrations.</param>
    /// <returns>Its connection string.</returns>
    public async Task<string> CreateDatabaseAsync(string name, bool migrate)
    {
        await using (var admin = new NpgsqlConnection(_container.GetConnectionString()))
        {
            await admin.OpenAsync();
            await TestSql.ExecuteAsync(admin, $"CREATE DATABASE \"{name}\"");
        }

        var connectionString = new NpgsqlConnectionStringBuilder(_container.GetConnectionString()) { Database = name }.ConnectionString;
        if (migrate)
        {
            await using var context = CreateContext(null, connectionString);
            await context.Database.MigrateAsync();
        }

        return connectionString;
    }

    /// <summary>Creates a context acting as <paramref name="userId"/> (or no user).</summary>
    /// <param name="userId">Current user, or <c>null</c>.</param>
    /// <param name="connectionString">Database; defaults to the shared one.</param>
    /// <param name="time">Clock for the timestamp interceptor.</param>
    /// <returns>A new context.</returns>
    public AppDbContext CreateContext(Guid? userId, string? connectionString = null, TimeProvider? time = null)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>();
        PersistenceSetup.ConfigureNpgsql(options, connectionString ?? ConnectionString);
        options.AddInterceptors(new TimestampInterceptor(time ?? TimeProvider.System));
        return new AppDbContext(options.Options, new FixedCurrentUser(userId));
    }
}

/// <summary>An <see cref="ICurrentUser"/> with a fixed value.</summary>
/// <param name="UserId">The user.</param>
public sealed record FixedCurrentUser(Guid? UserId) : ICurrentUser;
