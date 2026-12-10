using Headroom.Domain.Common;

namespace Headroom.Domain.Entities;

/// <summary>One execution of a background job (BLU-002 §3.18, BLU-003 §8).</summary>
public sealed class JobRun
{
    /// <summary>UUID v7 primary key.</summary>
    public Guid Id { get; set; }

    /// <summary>Registered job name, e.g. <c>sync-connections</c>.</summary>
    public required string JobName { get; set; }

    /// <summary>When the run started.</summary>
    public DateTimeOffset StartedAt { get; set; }

    /// <summary>When the run finished.</summary>
    public DateTimeOffset? FinishedAt { get; set; }

    /// <summary>Run state.</summary>
    public JobRunStatus Status { get; set; }

    /// <summary>JSON summary: outcome, counts and error summary.</summary>
    public string? Detail { get; set; }
}
