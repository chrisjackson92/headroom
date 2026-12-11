// Job runner (BLU-003 §8, GOV-008 §8). Reading guide:
//   RunAsync → resolve registration → take advisory lock (skip if held) → insert job_runs 'running'
//   → execute in a fresh scope → finish row as succeeded/failed with a JSON detail.
// Failure modes: an exception from the job is an infrastructure failure (per-user failures are already
// isolated by UserBatchProcessor). It is logged and recorded, and the outcome is Failed (CLI exit 1).
// If job_runs itself cannot be written (database down), the exception propagates to the CLI (exit 1).
using System.Text.Json;
using Headroom.Application.Abstractions;
using Headroom.Domain.Common;
using Headroom.Domain.Entities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Headroom.Application.Jobs;

/// <summary>Runs registered jobs with locking and <c>job_runs</c> recording.</summary>
public sealed partial class JobRunner(
    IEnumerable<JobRegistration> registrations,
    IJobLockProvider locks,
    IServiceScopeFactory scopeFactory,
    TimeProvider time,
    ILogger<JobRunner> logger)
{
    private static readonly JsonSerializerOptions DetailJson = new(JsonSerializerDefaults.Web);

    private readonly Dictionary<string, JobRegistration> _byName =
        registrations.ToDictionary(r => r.Name, StringComparer.Ordinal);

    /// <summary>Registered job names, sorted, for CLI usage text.</summary>
    /// <returns>The names.</returns>
    public IReadOnlyList<string> GetJobNames() => [.. _byName.Keys.Order(StringComparer.Ordinal)];

    /// <summary>Whether <paramref name="jobName"/> is registered.</summary>
    /// <param name="jobName">Candidate name.</param>
    /// <returns><c>true</c> if registered.</returns>
    public bool IsRegistered(string jobName) => _byName.ContainsKey(jobName);

    /// <summary>Runs <paramref name="jobName"/> once.</summary>
    /// <param name="jobName">A registered job name.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The run outcome.</returns>
    /// <exception cref="ArgumentException">The job is not registered.</exception>
    public async Task<JobRunOutcome> RunAsync(string jobName, CancellationToken cancellationToken)
    {
        if (!_byName.TryGetValue(jobName, out var registration))
        {
            throw new ArgumentException($"Unknown job '{jobName}'.", nameof(jobName));
        }

        await using var jobLock = await locks.TryAcquireAsync(jobName, cancellationToken);
        if (jobLock is null)
        {
            await RecordSkippedAsync(jobName, cancellationToken);
            LogSkipped(logger, jobName);
            return JobRunOutcome.Skipped;
        }

        var runId = await StartRunAsync(jobName, cancellationToken);
        LogStarted(logger, jobName, runId);
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var job = (IJob)scope.ServiceProvider.GetRequiredService(registration.JobType);
            var result = await job.ExecuteAsync(cancellationToken);

            await FinishRunAsync(runId, JobRunStatus.Succeeded, Detail("succeeded", result, null), cancellationToken);
            LogFinished(logger, jobName, runId, result.Processed, result.Failed);
            return JobRunOutcome.Succeeded;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Decision: the run must be recorded as failed whatever the cause; the type name is recorded
            // (never the message, which could carry provider text), and the full exception is logged.
            LogFailed(logger, ex, jobName, runId);
            await FinishRunAsync(runId, JobRunStatus.Failed, Detail("failed", null, ex.GetType().Name), CancellationToken.None);
            return JobRunOutcome.Failed;
        }
    }

    private static string Detail(string outcome, JobResult? result, string? error) =>
        JsonSerializer.Serialize(
            new
            {
                outcome,
                processed = result?.Processed ?? 0,
                failed = result?.Failed ?? 0,
                errors = result?.Errors ?? [],
                error,
            },
            DetailJson);

    private async Task RecordSkippedAsync(string jobName, CancellationToken cancellationToken)
    {
        // job_runs.status allows only running/succeeded/failed (BLU-002 §3.18), so a skipped run is a
        // succeeded run with outcome "skipped" in detail. See the SPR-001-BE Blockers table.
        var now = time.GetUtcNow();
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IAppDbContext>();
        db.JobRuns.Add(new JobRun
        {
            JobName = jobName,
            StartedAt = now,
            FinishedAt = now,
            Status = JobRunStatus.Succeeded,
            Detail = JsonSerializer.Serialize(new { outcome = "skipped", reason = "lock_held" }, DetailJson),
        });
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task<Guid> StartRunAsync(string jobName, CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IAppDbContext>();
        var run = new JobRun { JobName = jobName, StartedAt = time.GetUtcNow(), Status = JobRunStatus.Running };
        db.JobRuns.Add(run);
        await db.SaveChangesAsync(cancellationToken);
        return run.Id;
    }

    private async Task FinishRunAsync(Guid runId, JobRunStatus status, string detail, CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IAppDbContext>();
        var run = await db.JobRuns.FindAsync([runId], cancellationToken)
            ?? throw new InvalidOperationException($"job_runs row {runId} disappeared.");
        run.Status = status;
        run.FinishedAt = time.GetUtcNow();
        run.Detail = detail;
        await db.SaveChangesAsync(cancellationToken);
    }

    [LoggerMessage(EventId = 2101, Level = LogLevel.Information, Message = "Job {JobName} skipped: another run holds the lock")]
    private static partial void LogSkipped(ILogger logger, string jobName);

    [LoggerMessage(EventId = 2102, Level = LogLevel.Information, Message = "Job {JobName} started as run {JobRunId}")]
    private static partial void LogStarted(ILogger logger, string jobName, Guid jobRunId);

    [LoggerMessage(EventId = 2103, Level = LogLevel.Information, Message = "Job {JobName} run {JobRunId} succeeded: {Processed} processed, {Failed} failed")]
    private static partial void LogFinished(ILogger logger, string jobName, Guid jobRunId, int processed, int failed);

    [LoggerMessage(EventId = 2104, Level = LogLevel.Error, Message = "Job {JobName} run {JobRunId} failed")]
    private static partial void LogFailed(ILogger logger, Exception exception, string jobName, Guid jobRunId);
}
