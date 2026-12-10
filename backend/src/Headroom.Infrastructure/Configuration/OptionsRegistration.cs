using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Headroom.Infrastructure.Configuration;

/// <summary>Binds and validates options on start, so a missing key fails fast with its name (BLU-003 §10).</summary>
public static class OptionsRegistration
{
    /// <summary>Registers the options the jobs host needs.</summary>
    /// <param name="services">Service collection.</param>
    /// <param name="configuration">Configuration root.</param>
    /// <returns>The same collection.</returns>
    public static IServiceCollection AddCoreOptions(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        services.AddValidated<DatabaseOptions>(configuration.GetSection(DatabaseOptions.Section));
        services.AddOptions<TelemetryOptions>().Bind(configuration);
        return services;
    }

    /// <summary>Registers every BLU-003 §10 option for the API host.</summary>
    /// <param name="services">Service collection.</param>
    /// <param name="configuration">Configuration root.</param>
    /// <returns>The same collection.</returns>
    public static IServiceCollection AddAllOptions(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        services.AddCoreOptions(configuration);
        services.AddValidated<PlaidOptions>(configuration.GetSection(PlaidOptions.Section));
        services.AddValidated<CryptoOptions>(configuration.GetSection(CryptoOptions.Section));
        services.AddValidated<EmailOptions>(configuration.GetSection(EmailOptions.Section));
        services.AddValidated<SecurityOptions>(configuration.GetSection(SecurityOptions.Section));
        services.AddValidated<AppOptions>(configuration.GetSection(AppOptions.Section));
        services.AddSingleton<IValidateOptions<CryptoOptions>, CryptoOptionsValidator>();
        services.AddSingleton<IValidateOptions<EmailOptions>, EmailOptionsValidator>();
        services.AddSingleton<IValidateOptions<SecurityOptions>, SecurityOptionsValidator>();
        return services;
    }

    private static void AddValidated<TOptions>(this IServiceCollection services, IConfigurationSection section)
        where TOptions : class =>
        services.AddOptions<TOptions>().Bind(section).ValidateDataAnnotations().ValidateOnStart();
}
