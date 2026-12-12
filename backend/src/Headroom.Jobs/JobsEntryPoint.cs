// Jobs CLI (BLU-003 §8, GOV-008 §8): `dotnet Headroom.Jobs.dll <job-name>`. No in-process scheduler; the
// platform scheduler (Container Apps Jobs) invokes this. Exit codes: 0 success or skipped, 1 infrastructure
// failure, 2 usage error.
using Headroom.Application;
using Headroom.Application.Abstractions;
using Headroom.Application.Jobs;
using Headroom.Infrastructure;
using Headroom.Infrastructure.Configuration;
using Headroom.Infrastructure.Observability;
using Headroom.Infrastructure.Providers.Plaid;
using Headroom.Infrastructure.Security;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Serilog;
using Serilog.Context;

namespace Headroom.Jobs;

/// <summary>Testable body of the jobs CLI.</summary>
public static partial class JobsEntryPoint
{
    /// <summary>The job ran or was skipped because another run held the lock.</summary>
    public const int ExitSuccess = 0;

    /// <summary>Infrastructure failure (database down, job threw outside per-user isolation).</summary>
    public const int ExitFailure = 1;

    /// <summary>Missing or unknown job name.</summary>
    public const int ExitUsage = 2;

    /// <summary>Parses arguments, builds the host and runs one job.</summary>
    /// <param name="args">Command-line arguments; the first is the job name.</param>
    /// <param name="usage">Writer for usage text (stderr in production).</param>
    /// <param name="configure">Optional host customization (tests).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The process exit code.</returns>
    public static async Task<int> RunAsync(
        string[] args,
        TextWriter usage,
        Action<HostApplicationBuilder>? configure = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(usage);

        using var host = BuildHost(args.Length > 1 ? args[1..] : [], configure);
        var runner = host.Services.GetRequiredService<JobRunner>();
        if (args.Length == 0 || !runner.IsRegistered(args[0]))
        {
            await usage.WriteLineAsync(UsageText(args.Length == 0 ? null : args[0], runner.GetJobNames()));
            return ExitUsage;
        }

        var jobName = args[0];
        var logger = host.Services.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(JobsEntryPoint));
        using (LogContext.PushProperty("JobName", jobName))
        {
            try
            {
                await host.StartAsync(cancellationToken);
                var outcome = await runner.RunAsync(jobName, cancellationToken);
                return outcome == JobRunOutcome.Failed ? ExitFailure : ExitSuccess;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Decision: the CLI's root catch (GOV-004 §4). Anything escaping the runner is an
                // infrastructure failure; it is logged with its stack trace and mapped to exit code 1.
                LogInfrastructureFailure(logger, ex, jobName);
                return ExitFailure;
            }
            finally
            {
                await host.StopAsync(CancellationToken.None);
            }
        }
    }

    private static IHost BuildHost(string[] hostArgs, Action<HostApplicationBuilder>? configure)
    {
        var builder = Host.CreateApplicationBuilder(hostArgs);
        var services = builder.Services;
        services.AddSerilog((sp, logger) => HeadroomLogging.Configure(logger, builder.Configuration, sp), preserveStaticLogger: true);
        services.AddHeadroomTelemetry(builder.Configuration, "headroom-jobs");
        services.AddCoreOptions(builder.Configuration);
        services.AddProviderOptions(builder.Configuration, validateOnStart: false); // only the sync job needs them
        services.AddScoped<JobUserContext>();
        services.AddScoped<ICurrentUser>(sp => sp.GetRequiredService<JobUserContext>());
        services.AddPersistence();
        services.AddEnvelopeEncryption();
        services.AddPlaidProvider();
        services.AddApplicationJobs();
        configure?.Invoke(builder);
        return builder.Build();
    }

    private static string UsageText(string? requested, IReadOnlyList<string> jobNames)
    {
        var problem = requested is null ? "No job name given." : $"Unknown job '{requested}'.";
        return $"{problem}{Environment.NewLine}Usage: dotnet Headroom.Jobs.dll <job-name>{Environment.NewLine}"
            + $"Jobs: {string.Join(", ", jobNames)}";
    }

    [LoggerMessage(EventId = 3001, Level = LogLevel.Critical, Message = "Job {JobName} failed with an infrastructure error")]
    private static partial void LogInfrastructureFailure(Microsoft.Extensions.Logging.ILogger logger, Exception exception, string jobName);
}
