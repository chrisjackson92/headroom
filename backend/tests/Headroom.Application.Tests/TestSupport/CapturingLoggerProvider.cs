using Microsoft.Extensions.Logging;

namespace Headroom.Application.Tests.TestSupport;

/// <summary>Collects every log line (all levels, with exception text) so tests can prove secrets never appear in logs.</summary>
public sealed class CapturingLoggerProvider : ILoggerProvider, ILoggerFactory
{
    private readonly List<string> _lines = [];

    /// <summary>All lines written so far.</summary>
    public IReadOnlyList<string> Lines
    {
        get
        {
            lock (_lines)
            {
                return [.. _lines];
            }
        }
    }

    /// <summary>All lines joined, for substring assertions.</summary>
    public string Text => string.Join('\n', Lines);

    /// <summary>Creates a typed logger writing to this capture.</summary>
    /// <typeparam name="T">Category type.</typeparam>
    /// <returns>The logger.</returns>
    public ILogger<T> CreateLogger<T>() => new Logger<T>(this);

    /// <inheritdoc />
    public ILogger CreateLogger(string categoryName) => new Logger<object>(this);

    /// <inheritdoc />
    public void AddProvider(ILoggerProvider provider)
    {
    }

    /// <inheritdoc />
    public void Dispose()
    {
    }

    private void Add(string line)
    {
        lock (_lines)
        {
            _lines.Add(line);
        }
    }

    private sealed class Logger<T>(CapturingLoggerProvider owner) : ILogger<T>
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            owner.Add($"{logLevel}: {formatter(state, exception)} {exception}");
    }
}
