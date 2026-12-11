// In-process hand-off so a request never waits on the mail server: forgot-password and resend-confirmation would
// otherwise answer measurably slower when the account exists (CON-001 §2.5, no enumeration). This is a queue
// drained as messages arrive, not a scheduler (GOV-008 §8). Messages still queued if the process is killed are
// lost; every flow that sends one can be repeated by the user.
using System.Threading.Channels;
using Headroom.Application.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Headroom.Infrastructure.Email;

/// <summary>Accepts mail for later delivery.</summary>
public interface IEmailOutbox
{
    /// <summary>Queues a message without blocking.</summary>
    /// <param name="message">Message.</param>
    void Enqueue(EmailMessage message);
}

/// <summary>A bounded queue delivered by a background loop.</summary>
public sealed partial class BackgroundEmailOutbox(IServiceProvider services, ILogger<BackgroundEmailOutbox> logger)
    : BackgroundService, IEmailOutbox
{
    private const int Capacity = 1000;

    private readonly Channel<EmailMessage> _queue = Channel.CreateBounded<EmailMessage>(
        new BoundedChannelOptions(Capacity) { SingleReader = true, FullMode = BoundedChannelFullMode.Wait });

    /// <inheritdoc />
    public void Enqueue(EmailMessage message)
    {
        if (!_queue.Writer.TryWrite(message))
        {
            LogDropped(logger);
        }
    }

    /// <inheritdoc />
    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        // Close the queue and let the loop finish what is in it, up to the host's shutdown deadline.
        _queue.Writer.TryComplete();
        if (ExecuteTask is { } loop)
        {
            await Task.WhenAny(loop, Task.Delay(Timeout.Infinite, cancellationToken));
        }

        await base.StopAsync(cancellationToken);
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var message in _queue.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                // Resolved per message, so email settings are only needed once there is mail to send.
                await services.GetRequiredService<IEmailSender>().SendAsync(message, stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // The type only: mail exceptions can carry the recipient address (GOV-006).
                LogFailed(logger, ex.GetType().Name);
            }
        }
    }

    [LoggerMessage(EventId = 3101, Level = LogLevel.Error, Message = "Email delivery failed ({ErrorType})")]
    private static partial void LogFailed(ILogger logger, string errorType);

    [LoggerMessage(EventId = 3102, Level = LogLevel.Error, Message = "Email queue full; message dropped")]
    private static partial void LogDropped(ILogger logger);
}
