// T-037 acceptance: duplicate-Item guard per the BLU-002 unique indexes -> 409 duplicate_connection (CON-002 §3).
using Headroom.Application.Exceptions;
using Headroom.Application.Features.Connections;
using Headroom.Application.Tests.TestSupport;
using Headroom.Domain.Common;
using Headroom.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Headroom.Application.Tests.Connections;

/// <summary>Tests of <see cref="DuplicateConnectionGuard"/> against PostgreSQL.</summary>
public sealed class DuplicateConnectionGuardTests(PostgresFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    /// <summary>An active connection to the same institution is a duplicate; other users, environments and disconnected rows are not.</summary>
    /// <returns>A task.</returns>
    [Fact]
    public async Task PreCheckRejectsOnlyALiveConnectionOfTheSameUser()
    {
        var user = await UserGraph.SeedBareUserAsync(fixture, fixture.ConnectionString);
        var other = await UserGraph.SeedBareUserAsync(fixture, fixture.ConnectionString);
        var institution = "ins_" + Guid.NewGuid().ToString("N");
        await AddAsync(user, institution, itemId: "item-" + institution);

        await using var db = fixture.CreateContext(user);
        var guard = new DuplicateConnectionGuard(db);
        var duplicate = await Should.ThrowAsync<ConflictException>(
            () => guard.EnsureNotLinkedAsync(ProviderCode.Plaid, ProviderEnvironment.Sandbox, institution, Token));
        duplicate.Code.ShouldBe(ErrorCodes.DuplicateConnection);

        await guard.EnsureNotLinkedAsync(ProviderCode.Plaid, ProviderEnvironment.Production, institution, Token);
        await guard.EnsureNotLinkedAsync(ProviderCode.Plaid, ProviderEnvironment.Sandbox, "ins_other", Token);
        await using var otherDb = fixture.CreateContext(other);
        await new DuplicateConnectionGuard(otherDb).EnsureNotLinkedAsync(ProviderCode.Plaid, ProviderEnvironment.Sandbox, institution, Token);
    }

    /// <summary>A disconnected connection does not block linking the institution again.</summary>
    /// <returns>A task.</returns>
    [Fact]
    public async Task DisconnectedConnectionIsNotADuplicate()
    {
        var user = await UserGraph.SeedBareUserAsync(fixture, fixture.ConnectionString);
        var institution = "ins_" + Guid.NewGuid().ToString("N");
        await AddAsync(user, institution, itemId: "item-" + institution, status: ConnectionStatus.Disconnected);

        await using var db = fixture.CreateContext(user);
        await Should.NotThrowAsync(
            () => new DuplicateConnectionGuard(db).EnsureNotLinkedAsync(ProviderCode.Plaid, ProviderEnvironment.Sandbox, institution, Token));
    }

    /// <summary>When two requests race past the pre-check, the unique indexes catch the second and the guard recognizes it.</summary>
    /// <returns>A task.</returns>
    [Fact]
    public async Task RaceIsCaughtByTheUniqueIndexes()
    {
        var user = await UserGraph.SeedBareUserAsync(fixture, fixture.ConnectionString);
        var institution = "ins_" + Guid.NewGuid().ToString("N");
        await AddAsync(user, institution, itemId: "item-1-" + institution);

        // Same user and institution, different item: ux_connections_user_institution.
        var sameInstitution = await Should.ThrowAsync<DbUpdateException>(() => AddAsync(user, institution, itemId: "item-2-" + institution));
        DuplicateConnectionGuard.IsDuplicateViolation(sameInstitution).ShouldBeTrue();

        // Same provider item twice for different users: ux_connections_item.
        var other = await UserGraph.SeedBareUserAsync(fixture, fixture.ConnectionString);
        var sameItem = await Should.ThrowAsync<DbUpdateException>(() => AddAsync(other, "ins_x" + institution, itemId: "item-1-" + institution));
        DuplicateConnectionGuard.IsDuplicateViolation(sameItem).ShouldBeTrue();

        DuplicateConnectionGuard.Duplicate().Code.ShouldBe(ErrorCodes.DuplicateConnection);
    }

    private async Task AddAsync(Guid userId, string institutionId, string itemId, ConnectionStatus status = ConnectionStatus.Active)
    {
        await using var db = fixture.CreateContext(userId);
        db.Connections.Add(new Connection
        {
            UserId = userId,
            Provider = ProviderCode.Plaid,
            Environment = ProviderEnvironment.Sandbox,
            ExternalItemId = itemId,
            InstitutionId = institutionId,
            InstitutionName = "Test Bank",
            EncryptedCredential = [1],
            WrappedDataKey = [2],
            KeyVersion = "test",
            Status = status,
        });
        await db.SaveChangesAsync(Token);
    }
}
