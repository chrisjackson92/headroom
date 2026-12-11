using System.Collections.Concurrent;
using Headroom.Application.Abstractions;
using Headroom.Application.Jobs;
using Serilog.Core;
using Serilog.Events;

namespace Headroom.Application.Tests.Jobs;

/// <summary>Shared state between a test and the jobs it registers.</summary>
public sealed class JobTestState
{
    /// <summary>Set when <see cref="BlockingJob"/> has started executing.</summary>
    public TaskCompletionSource Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Completed by the test to let <see cref="BlockingJob"/> finish.</summary>
    public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>The user for whom <see cref="ThrowingUserJob"/> throws.</summary>
    public Guid FailingUser { get; set; }

    /// <summary>Users the throwing job saw, with the ICurrentUser value inside their scope.</summary>
    public ConcurrentDictionary<Guid, Guid?> ScopedUsers { get; } = new();
}

/// <summary>Holds the job lock until the test releases it.</summary>
/// <param name="state">Shared state.</param>
public sealed class BlockingJob(JobTestState state) : IJob
{
    /// <summary>Registered name.</summary>
    public const string Name = "test-blocking";

    /// <inheritdoc />
    public async Task<JobResult> ExecuteAsync(CancellationToken cancellationToken)
    {
        state.Entered.TrySetResult();
        await state.Release.Task.WaitAsync(cancellationToken);
        return new JobResult(0, 0, []);
    }
}

/// <summary>Throws for one user; succeeds for the rest.</summary>
/// <param name="batches">Batch processor.</param>
/// <param name="state">Shared state.</param>
public sealed class ThrowingUserJob(UserBatchProcessor batches, JobTestState state) : IJob
{
    /// <summary>Registered name.</summary>
    public const string Name = "test-throwing-user";

    /// <inheritdoc />
    public Task<JobResult> ExecuteAsync(CancellationToken cancellationToken) =>
        batches.ForEachUserAsync(Name, Work, cancellationToken);

    private Task Work(IServiceProvider services, Guid userId, CancellationToken cancellationToken)
    {
        state.ScopedUsers[userId] = ((ICurrentUser)services.GetService(typeof(ICurrentUser))!).UserId;
        return userId == state.FailingUser
            ? throw new InvalidOperationException("simulated failure for one user")
            : Task.CompletedTask;
    }
}

/// <summary>Serilog sink keeping events in memory.</summary>
public sealed class JobLogSink : ILogEventSink
{
    private readonly ConcurrentQueue<LogEvent> _events = new();

    /// <summary>Captured events.</summary>
    public IReadOnlyList<LogEvent> Events => [.. _events];

    /// <inheritdoc />
    public void Emit(LogEvent logEvent) => _events.Enqueue(logEvent);
}
