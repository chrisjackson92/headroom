using Headroom.Application.Jobs;
using Microsoft.Extensions.DependencyInjection;

namespace Headroom.Application;

/// <summary>Service registration for the Application layer.</summary>
public static class DependencyInjection
{
    /// <summary>Registers the job runner, batch processor and built-in jobs.</summary>
    /// <param name="services">Service collection.</param>
    /// <returns>The same collection.</returns>
    public static IServiceCollection AddApplicationJobs(this IServiceCollection services)
    {
        services.AddSingleton<JobRunner>();
        services.AddScoped<UserBatchProcessor>();
        services.AddJob<NoopJob>(NoopJob.Name);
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
