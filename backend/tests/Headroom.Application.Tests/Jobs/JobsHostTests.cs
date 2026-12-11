using System.Text.Json;
using Headroom.Application.Jobs;
using Headroom.Application.Tests.TestSupport;
using Headroom.Domain.Common;
using Headroom.Domain.Entities;
using Headroom.Jobs;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog.Core;
using Serilog.Events;

namespace Headroom.Application.Tests.Jobs;

/// <summary>The jobs CLI end to end against PostgreSQL (BLU-003 §8; SPR-001-BE T-008).</summary>
public sealed class JobsHostTests(PostgresFixture fixture)
{
    private readonly JobTestState _state = new();
    private readonly JobLogSink _logs = new();

    /// <summary>No job name: exit 2 and usage text listing the jobs.</summary>
    [Fact]
    public async Task MissingJobNameIsUsageError()
    {
        using var usage = new StringWriter();
        var exit = await JobsEntryPoint.RunAsync([], usage, Configure(UnreachableDatabase), TestContext.Current.CancellationToken);

        exit.ShouldBe(JobsEntryPoint.ExitUsage);
        usage.ToString().ShouldContain("Usage: dotnet Headroom.Jobs.dll <job-name>");
        usage.ToString().ShouldContain(NoopJob.Name);
    }

    /// <summary>Unknown job: exit 2 and usage text naming it.</summary>
    [Fact]
    public async Task UnknownJobIsUsageError()
    {
        using var usage = new StringWriter();
        var exit = await JobsEntryPoint.RunAsync(["no-such-job"], usage, Configure(UnreachableDatabase), TestContext.Current.CancellationToken);

        exit.ShouldBe(JobsEntryPoint.ExitUsage);
        usage.ToString().ShouldContain("Unknown job 'no-such-job'");
    }

    /// <summary>noop runs and records a succeeded job_runs row.</summary>
    [Fact]
    public async Task NoopSucceedsAndIsRecorded()
    {
        var cs = await fixture.CreateDatabaseAsync("jobs_noop", migrate: true);
        await UserGraph.SeedBareUserAsync(fixture, cs);

        var exit = await RunAsync(NoopJob.Name, cs);

        exit.ShouldBe(JobsEntryPoint.ExitSuccess);
        var run = (await RunsAsync(cs)).ShouldHaveSingleItem();
        run.JobName.ShouldBe(NoopJob.Name);
        run.Status.ShouldBe(JobRunStatus.Succeeded);
        run.FinishedAt.ShouldNotBeNull();
        Detail(run).GetProperty("outcome").GetString().ShouldBe("succeeded");
        Detail(run).GetProperty("processed").GetInt32().ShouldBe(1);
    }

    /// <summary>Two concurrent runs: one runs, the other records skipped and exits 0.</summary>
    [Fact]
    public async Task ConcurrentRunIsSkipped()
    {
        var cs = await fixture.CreateDatabaseAsync("jobs_concurrent", migrate: true);

        var first = RunAsync(BlockingJob.Name, cs);
        await _state.Entered.Task.WaitAsync(TimeSpan.FromSeconds(60), TestContext.Current.CancellationToken);

        var second = await RunAsync(BlockingJob.Name, cs);
        _state.Release.SetResult();
        var firstExit = await first;

        second.ShouldBe(JobsEntryPoint.ExitSuccess);
        firstExit.ShouldBe(JobsEntryPoint.ExitSuccess);
        var runs = await RunsAsync(cs);
        runs.Count.ShouldBe(2);
        runs.Select(r => r.Status).Order().ShouldBe([JobRunStatus.Succeeded, JobRunStatus.Skipped]);
        runs.Single(r => r.Status == JobRunStatus.Skipped).FinishedAt.ShouldNotBeNull();
        runs.Select(r => Detail(r).GetProperty("outcome").GetString()).Order(StringComparer.Ordinal)
            .ShouldBe(["skipped", "succeeded"]);
    }

    /// <summary>A user that throws is logged and counted; other users run; the run succeeds.</summary>
    [Fact]
    public async Task ThrowingUserIsIsolatedLoggedAndCounted()
    {
        var cs = await fixture.CreateDatabaseAsync("jobs_isolation", migrate: true);
        var users = new List<Guid>();
        for (var i = 0; i < 3; i++)
        {
            users.Add(await UserGraph.SeedBareUserAsync(fixture, cs));
        }

        _state.FailingUser = users[1];

        var exit = await RunAsync(ThrowingUserJob.Name, cs);

        exit.ShouldBe(JobsEntryPoint.ExitSuccess);
        _state.ScopedUsers.Keys.Order().ShouldBe(users.Order());
        _state.ScopedUsers.ShouldAllBe(kv => kv.Value == kv.Key, "each user runs in a scope acting as that user");
        var run = (await RunsAsync(cs)).ShouldHaveSingleItem();
        run.Status.ShouldBe(JobRunStatus.Succeeded);
        Detail(run).GetProperty("processed").GetInt32().ShouldBe(2);
        Detail(run).GetProperty("failed").GetInt32().ShouldBe(1);
        _logs.Events.ShouldContain(e => e.Level == LogEventLevel.Error
            && e.Exception is InvalidOperationException
            && e.Properties.ContainsKey("UserId")
            && e.Properties["UserId"].ToString().Contains(users[1].ToString(), StringComparison.Ordinal));
    }

    /// <summary>Database unreachable: exit 1.</summary>
    [Fact]
    public async Task DatabaseDownIsInfrastructureFailure()
    {
        var exit = await RunAsync(NoopJob.Name, UnreachableDatabase);
        exit.ShouldBe(JobsEntryPoint.ExitFailure);
    }

    /// <summary>A missing connection string fails with exit 1.</summary>
    [Fact]
    public async Task MissingConnectionStringIsInfrastructureFailure()
    {
        using var usage = new StringWriter();
        var exit = await JobsEntryPoint.RunAsync([NoopJob.Name], usage, Configure(null), TestContext.Current.CancellationToken);
        exit.ShouldBe(JobsEntryPoint.ExitFailure);
    }

    private const string UnreachableDatabase =
        "Host=127.0.0.1;Port=1;Database=headroom;Username=headroom;Password=not-a-secret;Timeout=2";

    private async Task<int> RunAsync(string job, string connectionString)
    {
        using var usage = new StringWriter();
        return await JobsEntryPoint.RunAsync([job], usage, Configure(connectionString), TestContext.Current.CancellationToken);
    }

    private Action<HostApplicationBuilder> Configure(string? connectionString) => builder =>
    {
        builder.Configuration.Sources.Clear();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Headroom"] = connectionString,
        });
        builder.Services.AddSingleton(_state);
        builder.Services.AddSingleton<ILogEventSink>(_logs);
        builder.Services.AddJob<BlockingJob>(BlockingJob.Name);
        builder.Services.AddJob<ThrowingUserJob>(ThrowingUserJob.Name);
    };

    private async Task<List<JobRun>> RunsAsync(string connectionString)
    {
        await using var db = fixture.CreateContext(null, connectionString);
        return await db.JobRuns.AsNoTracking().ToListAsync(TestContext.Current.CancellationToken);
    }

    private static JsonElement Detail(JobRun run)
    {
        using var document = JsonDocument.Parse(run.Detail!);
        return document.RootElement.Clone();
    }
}
