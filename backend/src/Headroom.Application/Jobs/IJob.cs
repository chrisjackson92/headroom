namespace Headroom.Application.Jobs;

/// <summary>
/// A background job invoked by name from the jobs CLI (BLU-003 §8, GOV-008 §8). Implementations must be
/// idempotent: running twice leaves the same state. They run inside <see cref="JobRunner"/>, which records
/// <c>job_runs</c> and holds the per-job advisory lock.
/// </summary>
public interface IJob
{
    /// <summary>Executes the job once.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Counts and an error summary for <c>job_runs.detail</c>.</returns>
    Task<JobResult> ExecuteAsync(CancellationToken cancellationToken);
}

/// <summary>Outcome counts of one job execution.</summary>
/// <param name="Processed">Units (usually users) processed successfully.</param>
/// <param name="Failed">Units that failed and were isolated.</param>
/// <param name="Errors">Short error summaries: user ID and exception type only, never messages or secrets.</param>
public sealed record JobResult(int Processed, int Failed, IReadOnlyList<string> Errors)
{
    /// <summary>A result with nothing processed.</summary>
    public static JobResult Empty { get; } = new(0, 0, []);
}

/// <summary>Registers a job type under its CLI name.</summary>
/// <param name="Name">CLI name, e.g. <c>noop</c>.</param>
/// <param name="JobType">Concrete <see cref="IJob"/> type, resolved from a fresh DI scope per run.</param>
public sealed record JobRegistration(string Name, Type JobType);

/// <summary>Final state of a <see cref="JobRunner"/> invocation.</summary>
public enum JobRunOutcome
{
    /// <summary>The job ran to completion (per-user failures may have been isolated).</summary>
    Succeeded,

    /// <summary>Another run held the job's lock; nothing was done.</summary>
    Skipped,

    /// <summary>Infrastructure failure.</summary>
    Failed,
}
