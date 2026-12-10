// SECURITY-CRITICAL: requires independent review
// Proves the per-user query filter (BLU-002 §1.1, BLU-003 §4.4) for EVERY user-owned entity: user A's
// context never returns user B's rows, and a context with no user returns nothing.
using System.Reflection;
using Headroom.Application.Tests.TestSupport;
using Headroom.Domain.Common;
using Headroom.Domain.Entities;
using Headroom.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Headroom.Application.Tests.Persistence;

/// <summary>Tenant isolation through the global query filter.</summary>
public sealed class IsolationTests(PostgresFixture fixture)
{
    private static readonly MethodInfo OwnerIdsMethod =
        typeof(IsolationTests).GetMethod(nameof(OwnerIdsAsync), BindingFlags.NonPublic | BindingFlags.Static)!;

    /// <summary>The entities the filter must cover: every IUserOwned type plus audit_events.</summary>
    public static TheoryData<string> ScopedEntities()
    {
        var types = typeof(IUserOwned).Assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false } && typeof(IUserOwned).IsAssignableFrom(t))
            .Append(typeof(AuditEvent))
            .Select(t => t.Name)
            .Order(StringComparer.Ordinal);
        return [.. types];
    }

    /// <summary>The theory covers all 16 user-owned tables (guards against a new entity being skipped).</summary>
    [Fact]
    public void EveryUserOwnedEntityIsCovered()
    {
        ScopedEntities().Count.ShouldBe(16);
        using var db = fixture.CreateContext(null);
        var filtered = db.Model.GetEntityTypes().Where(e => e.GetDeclaredQueryFilters().Count > 0).Select(e => e.ClrType.Name);
        filtered.Order(StringComparer.Ordinal).ShouldBe(ScopedEntities().Select(r => r.Data).Order(StringComparer.Ordinal));
    }

    /// <summary>User A sees only A's rows; B only B's; no user sees nothing.</summary>
    /// <param name="entityName">Entity type name.</param>
    [Theory]
    [MemberData(nameof(ScopedEntities))]
    public async Task UsersCannotReadEachOthersRows(string entityName)
    {
        var userA = await UserGraph.SeedAsync(fixture);
        var userB = await UserGraph.SeedAsync(fixture);
        var entityType = typeof(AuditEvent).Assembly.GetTypes().Single(t => t.Name == entityName && t.Namespace == typeof(AuditEvent).Namespace);

        var seenByA = await OwnerIdsFor(entityType, userA);
        var seenByB = await OwnerIdsFor(entityType, userB);
        var seenByNobody = await OwnerIdsFor(entityType, null);

        seenByA.ShouldNotBeEmpty();
        seenByA.ShouldAllBe(id => id == userA);
        seenByB.ShouldNotBeEmpty();
        seenByB.ShouldAllBe(id => id == userB);
        seenByNobody.ShouldBeEmpty();
    }

    /// <summary>Lookup by primary key of another user's row behaves as not found.</summary>
    [Fact]
    public async Task FindByIdOfAnotherUsersRowReturnsNull()
    {
        var userA = await UserGraph.SeedAsync(fixture);
        var userB = await UserGraph.SeedAsync(fixture);
        Guid accountOfB;
        await using (var asB = fixture.CreateContext(userB))
        {
            accountOfB = await asB.Accounts.Select(a => a.Id).SingleAsync(TestContext.Current.CancellationToken);
        }

        await using var asA = fixture.CreateContext(userA);
        (await asA.Accounts.FirstOrDefaultAsync(a => a.Id == accountOfB, TestContext.Current.CancellationToken)).ShouldBeNull();
    }

    private async Task<List<Guid?>> OwnerIdsFor(Type entityType, Guid? userId)
    {
        await using var db = fixture.CreateContext(userId);
        var task = (Task<List<Guid?>>)OwnerIdsMethod.MakeGenericMethod(entityType).Invoke(null, [db])!;
        return await task;
    }

    private static Task<List<Guid?>> OwnerIdsAsync<TEntity>(AppDbContext db)
        where TEntity : class =>
        db.Set<TEntity>().Select(e => EF.Property<Guid?>(e, "UserId")).ToListAsync(TestContext.Current.CancellationToken);
}
