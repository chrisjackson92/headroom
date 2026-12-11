namespace Headroom.Application.Jobs;

/// <summary>
/// Verification job (SPR-001-BE T-008): walks every user through <see cref="UserBatchProcessor"/> and does
/// nothing, proving the CLI, lock, batching and <c>job_runs</c> wiring end to end.
/// </summary>
public sealed class NoopJob(UserBatchProcessor batches) : IJob
{
    /// <summary>CLI name.</summary>
    public const string Name = "noop";

    /// <inheritdoc />
    public Task<JobResult> ExecuteAsync(CancellationToken cancellationToken) =>
        batches.ForEachUserAsync(Name, static (_, _, _) => Task.CompletedTask, cancellationToken);
}
