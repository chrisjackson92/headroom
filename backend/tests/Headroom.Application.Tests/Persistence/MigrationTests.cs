using Headroom.Application.Tests.TestSupport;
using Headroom.Domain.Common;
using Headroom.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Time.Testing;

namespace Headroom.Application.Tests.Persistence;

/// <summary>Migrations apply to an empty database, reverse cleanly (BLU-002 §6.2), and EF conventions hold.</summary>
public sealed class MigrationTests(PostgresFixture fixture)
{
    /// <summary>Up from empty, Down to zero, Up again: all succeed and no migration is pending.</summary>
    [Fact]
    public async Task MigrationsApplyToEmptyDatabaseAndReverse()
    {
        var connectionString = await fixture.CreateDatabaseAsync("headroom_updown", migrate: false);
        await using var db = fixture.CreateContext(null, connectionString);
        var ct = TestContext.Current.CancellationToken;

        await db.Database.MigrateAsync(ct);
        (await db.Database.GetPendingMigrationsAsync(ct)).ShouldBeEmpty();
        (await db.BudgetStyles.CountAsync(ct)).ShouldBe(6);

        await db.Database.GetService<IMigrator>().MigrateAsync(Migration.InitialDatabase, ct);
        (await db.Database.GetAppliedMigrationsAsync(ct)).ShouldBeEmpty();

        await db.Database.MigrateAsync(ct);
        (await db.Database.GetAppliedMigrationsAsync(ct)).ShouldNotBeEmpty();
        (await db.CategoryTemplates.CountAsync(ct)).ShouldBe(47);
    }

    /// <summary>Rolling AddSkippedJobStatus back keeps skipped runs, as succeeded, and restores the old CHECK.</summary>
    [Fact]
    public async Task SkippedJobStatusMigrationReversesWithoutLosingRows()
    {
        var connectionString = await fixture.CreateDatabaseAsync("headroom_skipped_down", migrate: true);
        await using var db = fixture.CreateContext(null, connectionString);
        var ct = TestContext.Current.CancellationToken;
        await db.Database.ExecuteSqlAsync(
            $"INSERT INTO job_runs (id, job_name, started_at, status) VALUES ({Guid.CreateVersion7()}, 'noop', now(), 'skipped')", ct);

        await db.Database.GetService<IMigrator>().MigrateAsync("20261210054950_InitialSchema", ct);

        (await db.Database.SqlQuery<string>($"SELECT status AS \"Value\" FROM job_runs").SingleAsync(ct)).ShouldBe("succeeded");
        await Should.ThrowAsync<Npgsql.PostgresException>(() =>
            db.Database.ExecuteSqlAsync($"UPDATE job_runs SET status = 'skipped'", ct));

        await db.Database.MigrateAsync(ct);
        await db.Database.ExecuteSqlAsync($"UPDATE job_runs SET status = 'skipped'", ct);
    }

    /// <summary>Keys are UUID v7 generated app-side; timestamps come from TimeProvider.</summary>
    [Fact]
    public async Task KeysAreUuidV7AndTimestampsUseTimeProvider()
    {
        var userId = await UserGraph.SeedAsync(fixture);
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 9, 15, 4, 5, TimeSpan.Zero));
        await using var db = fixture.CreateContext(userId, time: clock);
        var limit = new SpendingLimit { UserId = userId, Name = "Coffee", Period = LimitPeriod.Week, CapAmount = 25m };
        db.SpendingLimits.Add(limit);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        limit.Id.Version.ShouldBe(7);
        limit.CreatedAt.ShouldBe(clock.GetUtcNow());
        limit.UpdatedAt.ShouldBe(clock.GetUtcNow());

        clock.Advance(TimeSpan.FromMinutes(5));
        limit.CapAmount = 30m;
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        limit.UpdatedAt.ShouldBe(clock.GetUtcNow());
        limit.CreatedAt.ShouldBe(clock.GetUtcNow() - TimeSpan.FromMinutes(5));
    }

    /// <summary>Enums are stored as their snake_case text and CHECK constraints reject other values.</summary>
    [Fact]
    public async Task EnumsRoundTripAsTextAndChecksRejectUnknownValues()
    {
        var userId = await UserGraph.SeedAsync(fixture);
        var ct = TestContext.Current.CancellationToken;
        await using var db = fixture.CreateContext(userId);

        var stored = await db.Database
            .SqlQuery<string>($"SELECT status AS \"Value\" FROM connections WHERE user_id = {userId}")
            .SingleAsync(ct);
        stored.ShouldBe("active");

        var connection = await db.Connections.SingleAsync(ct);
        connection.Status = ConnectionStatus.ReauthRequired;
        await db.SaveChangesAsync(ct);
        (await db.Database.SqlQuery<string>($"SELECT status AS \"Value\" FROM connections WHERE user_id = {userId}").SingleAsync(ct))
            .ShouldBe("reauth_required");

        await Should.ThrowAsync<Npgsql.PostgresException>(() =>
            db.Database.ExecuteSqlAsync($"UPDATE connections SET status = 'bogus' WHERE user_id = {userId}", ct));
    }
}
