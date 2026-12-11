namespace Headroom.Application.Jobs;

/// <summary>Cross-process mutual exclusion per job name (GOV-008 §8: Postgres advisory lock).</summary>
public interface IJobLockProvider
{
    /// <summary>Tries to take the global lock for <paramref name="jobName"/> without waiting.</summary>
    /// <param name="jobName">Job name; the lock key derives from it.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A handle that releases the lock when disposed, or <c>null</c> if another run holds it.</returns>
    Task<IAsyncDisposable?> TryAcquireAsync(string jobName, CancellationToken cancellationToken);
}

/// <summary>Enumerates user IDs for batch jobs without exposing the Identity user entity.</summary>
public interface IUserDirectory
{
    /// <summary>Returns up to <paramref name="take"/> user IDs ordered by ID, strictly after <paramref name="afterId"/>.</summary>
    /// <param name="afterId">Keyset cursor; <c>null</c> for the first page.</param>
    /// <param name="take">Page size.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The next page of IDs; empty when exhausted.</returns>
    Task<IReadOnlyList<Guid>> GetUserIdsAfterAsync(Guid? afterId, int take, CancellationToken cancellationToken);
}
