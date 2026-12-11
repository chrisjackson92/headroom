using Headroom.Application.Abstractions;
using Headroom.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(Headroom.Api.Tests.TestSupport.ApiDatabase))]

namespace Headroom.Api.Tests.TestSupport;

/// <summary>One migrated PostgreSQL 16 container for the API tests; tests isolate themselves by unique email.</summary>
public sealed class ApiDatabase : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:16").Build();

    /// <summary>Connection string of the migrated database.</summary>
    public string ConnectionString => _container.GetConnectionString();

    /// <inheritdoc />
    public async ValueTask InitializeAsync()
    {
        await _container.StartAsync();
        await using var context = CreateContext(null);
        await context.Database.MigrateAsync();
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync() => _container.DisposeAsync();

    /// <summary>A context acting as <paramref name="userId"/>, for arranging and asserting.</summary>
    /// <param name="userId">Query-filter user, or <c>null</c>.</param>
    /// <returns>A new context.</returns>
    public AppDbContext CreateContext(Guid? userId)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>();
        PersistenceSetup.ConfigureNpgsql(options, ConnectionString);
        options.AddInterceptors(new TimestampInterceptor(TimeProvider.System));
        return new AppDbContext(options.Options, new FixedUser(userId));
    }

    private sealed record FixedUser(Guid? UserId) : ICurrentUser;
}
