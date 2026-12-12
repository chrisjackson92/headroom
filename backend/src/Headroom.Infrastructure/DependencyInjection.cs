using Headroom.Application.Abstractions;
using Headroom.Application.Jobs;
using Headroom.Infrastructure.Configuration;
using Headroom.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Headroom.Infrastructure;

/// <summary>Service registration for the Infrastructure layer.</summary>
public static class DependencyInjection
{
    /// <summary>
    /// Registers the database context, the <see cref="IAppDbContext"/> port, the timestamp interceptor, job
    /// locking and the user directory. The host must register <see cref="ICurrentUser"/> and the options.
    /// </summary>
    /// <param name="services">Service collection.</param>
    /// <returns>The same collection.</returns>
    public static IServiceCollection AddPersistence(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<TimestampInterceptor>();
        services.AddDbContext<AppDbContext>((sp, options) =>
        {
            PersistenceSetup.ConfigureNpgsql(options, sp.GetRequiredService<IOptions<DatabaseOptions>>().Value.Headroom);
            options.AddInterceptors(sp.GetRequiredService<TimestampInterceptor>());
        });
        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<IUserDirectory, UserDirectory>();
        services.AddScoped<IConnectionDirectory, ConnectionDirectory>();
        services.AddScoped<IUserTimeZones, UserTimeZones>();
        services.AddSingleton<IJobLockProvider, PostgresJobLockProvider>();
        return services;
    }
}
