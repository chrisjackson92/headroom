using FluentValidation;
using Headroom.Application.Features.Accounts;
using Headroom.Application.Features.Auth;
using Headroom.Application.Features.Connections;
using Headroom.Application.Features.Profile;
using Headroom.Application.Features.Security;
using Headroom.Application.Jobs;
using Microsoft.Extensions.DependencyInjection;

namespace Headroom.Application;

/// <summary>Service registration for the Application layer.</summary>
public static class DependencyInjection
{
    /// <summary>
    /// Registers the identity services and request validators. The host supplies the account, session, email,
    /// breach-check and request-metadata ports.
    /// </summary>
    /// <param name="services">Service collection.</param>
    /// <returns>The same collection.</returns>
    public static IServiceCollection AddApplicationIdentity(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);
        services.AddScoped<AuditLog>();
        services.AddScoped<LockoutGuard>();
        services.AddScoped<MeReader>();
        services.AddScoped<RegistrationService>();
        services.AddScoped<SignInService>();
        services.AddScoped<PasswordResetService>();
        services.AddScoped<ProfileService>();
        services.AddScoped<MfaService>();
        services.AddScoped<AccountDeletionService>();
        services.AddScoped<SecurityEventService>();
        return services;
    }

    /// <summary>Registers the connection, sync, account and net worth services. The host supplies the provider, encryption and clock ports.</summary>
    /// <param name="services">Service collection.</param>
    /// <returns>The same collection.</returns>
    public static IServiceCollection AddApplicationConnections(this IServiceCollection services)
    {
        services.AddScoped<DuplicateConnectionGuard>();
        services.AddScoped<ConnectionRevoker>();
        services.AddScoped<IdempotencyService>();
        services.AddScoped<ConnectionService>();
        services.AddApplicationSync();
        services.AddScoped<WebhookService>();
        services.AddScoped<WebhookProcessor>();
        services.AddScoped<AccountService>();
        services.AddScoped<NetWorthService>();
        return services;
    }

    /// <summary>Registers what a sync needs, shared by the API host (connections) and the jobs host.</summary>
    /// <param name="services">Service collection.</param>
    /// <returns>The same collection.</returns>
    public static IServiceCollection AddApplicationSync(this IServiceCollection services)
    {
        services.AddScoped<ConnectionSyncService>();
        services.AddScoped<BalanceSnapshotService>();
        services.AddScoped<IPostSyncHook, NoopPostSyncHook>();
        return services;
    }

    /// <summary>Registers the job runner, batch processor and built-in jobs.</summary>
    /// <param name="services">Service collection.</param>
    /// <returns>The same collection.</returns>
    public static IServiceCollection AddApplicationJobs(this IServiceCollection services)
    {
        services.AddSingleton<JobRunner>();
        services.AddScoped<UserBatchProcessor>();
        services.AddApplicationSync();
        services.AddJob<NoopJob>(NoopJob.Name);
        services.AddJob<SnapshotBalancesJob>(SnapshotBalancesJob.Name);
        services.AddJob<SyncConnectionsJob>(SyncConnectionsJob.Name);
        return services;
    }

    /// <summary>Registers <typeparamref name="TJob"/> under <paramref name="name"/>.</summary>
    /// <typeparam name="TJob">Job type; resolved from a fresh scope per run.</typeparam>
    /// <param name="services">Service collection.</param>
    /// <param name="name">CLI name.</param>
    /// <returns>The same collection.</returns>
    public static IServiceCollection AddJob<TJob>(this IServiceCollection services, string name)
        where TJob : class, IJob
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        services.AddScoped<TJob>();
        services.AddSingleton(new JobRegistration(name, typeof(TJob)));
        return services;
    }
}
