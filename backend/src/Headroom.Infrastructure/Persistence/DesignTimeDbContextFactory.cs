using Headroom.Application.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Headroom.Infrastructure.Persistence;

/// <summary>
/// Used only by <c>dotnet ef</c> (migrations and the migration bundle). The connection string is a
/// credential-free placeholder: migrations are generated without a database, and the bundle receives the
/// real connection string at run time through <c>--connection</c> (CD, A-022).
/// </summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    /// <summary>Placeholder used only when no connection is supplied.</summary>
    public const string PlaceholderConnection = "Host=localhost;Port=5432;Database=headroom;Username=headroom";

    /// <inheritdoc />
    public AppDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>();
        PersistenceSetup.ConfigureNpgsql(options, PlaceholderConnection);
        return new AppDbContext(options.Options, new NoUser());
    }

    private sealed class NoUser : ICurrentUser
    {
        public Guid? UserId => null;
    }
}
