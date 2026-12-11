// Per-user loop for jobs (BLU-003 §8): users in batches of 50, each in its own DI scope with the user entered
// in JobUserContext, and per-user error isolation (GOV-004: one user's failure is logged, not fatal).
// Consumers: every job that touches user-owned data.
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Headroom.Application.Jobs;

/// <summary>Runs a unit of work once per user with failure isolation.</summary>
public sealed partial class UserBatchProcessor(
    IUserDirectory users,
    IServiceScopeFactory scopeFactory,
    ILogger<UserBatchProcessor> logger)
{
    /// <summary>Users loaded per page (BLU-003 §8).</summary>
    public const int BatchSize = 50;

    /// <summary>Cap on error summaries kept in <c>job_runs.detail</c>.</summary>
    public const int MaxErrorSummaries = 20;

    /// <summary>Invokes <paramref name="work"/> for every user.</summary>
    /// <param name="jobName">Job name, for logs.</param>
    /// <param name="work">Work for one user; receives the user-scoped service provider and the user ID.</param>
    /// <param name="cancellationToken">Cancellation token. Cancellation stops the loop and propagates.</param>
    /// <returns>Processed and failed counts with error summaries.</returns>
    public async Task<JobResult> ForEachUserAsync(
        string jobName,
        Func<IServiceProvider, Guid, CancellationToken, Task> work,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(jobName);
        ArgumentNullException.ThrowIfNull(work);

        var processed = 0;
        var failed = 0;
        var errors = new List<string>();
        Guid? cursor = null;

        while (true)
        {
            var batch = await users.GetUserIdsAfterAsync(cursor, BatchSize, cancellationToken);
            if (batch.Count == 0)
            {
                break;
            }

            foreach (var userId in batch)
            {
                if (await TryRunForUserAsync(jobName, userId, work, cancellationToken))
                {
                    processed++;
                    continue;
                }

                failed++;
                if (errors.Count < MaxErrorSummaries)
                {
                    errors.Add($"user {userId}: failed");
                }
            }

            cursor = batch[^1];
        }

        return new JobResult(processed, failed, errors);
    }

    private async Task<bool> TryRunForUserAsync(
        string jobName,
        Guid userId,
        Func<IServiceProvider, Guid, CancellationToken, Task> work,
        CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<JobUserContext>().Enter(userId);
        try
        {
            await work(scope.ServiceProvider, userId, cancellationToken);
            return true;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Decision: catch-all is deliberate here. Per-user isolation is a BLU-003 §8 requirement; the
            // exception is logged with its stack trace and counted, and the batch continues.
            LogUserFailed(logger, ex, jobName, userId);
            return false;
        }
    }

    [LoggerMessage(EventId = 2001, Level = LogLevel.Error, Message = "Job {JobName} failed for user {UserId}")]
    private static partial void LogUserFailed(ILogger logger, Exception exception, string jobName, Guid userId);
}
