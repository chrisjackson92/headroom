using System.Collections.Concurrent;
using Serilog.Core;
using Serilog.Events;

namespace Headroom.Api.Tests.TestSupport;

/// <summary>A Serilog sink (picked up through <c>ReadFrom.Services</c>) that keeps every event in memory.</summary>
public sealed class CapturedLogs : ILogEventSink
{
    private readonly ConcurrentQueue<LogEvent> _events = new();

    /// <summary>Events captured so far.</summary>
    public IReadOnlyList<LogEvent> Events => [.. _events];

    /// <inheritdoc />
    public void Emit(LogEvent logEvent) => _events.Enqueue(logEvent);
}
