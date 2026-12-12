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
    /// <param name="validateOnStart">
    /// <c>false</c> only for build-time OpenAPI generation, which starts the host without configuration;
    /// options are then still validated on first use.
    /// </param>
    /// <returns>The same collection.</returns>
    public static IServiceCollection AddCoreOptions(
        this IServiceCollection services, IConfiguration configuration, bool validateOnStart = true)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        services.AddValidated<DatabaseOptions>(configuration.GetSection(DatabaseOptions.Section), validateOnStart);
        services.AddOptions<TelemetryOptions>().Bind(configuration);
        return services;
    }

    /// <summary>Registers every BLU-003 §10 option for the API host.</summary>
    /// <param name="services">Service collection.</param>
    /// <param name="configuration">Configuration root.</param>
    /// <param name="validateOnStart">See <see cref="AddCoreOptions"/>.</param>
    /// <returns>The same collection.</returns>
    public static IServiceCollection AddAllOptions(
        this IServiceCollection services, IConfiguration configuration, bool validateOnStart = true)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        services.AddCoreOptions(configuration, validateOnStart);
        services.AddProviderOptions(configuration, validateOnStart);
        services.AddValidated<EmailOptions>(configuration.GetSection(EmailOptions.Section), validateOnStart);
        services.AddValidated<SecurityOptions>(configuration.GetSection(SecurityOptions.Section), validateOnStart);
        services.AddValidated<AppOptions>(configuration.GetSection(AppOptions.Section), validateOnStart);
        services.AddSingleton<IValidateOptions<EmailOptions>, EmailOptionsValidator>();
        services.AddSingleton<IValidateOptions<SecurityOptions>, SecurityOptionsValidator>();
        return services;
    }

    /// <summary>Registers the options needed to talk to providers and encrypt their credentials (<c>Plaid:*</c>, <c>Crypto:*</c>).</summary>
    /// <param name="services">Service collection.</param>
    /// <param name="configuration">Configuration root.</param>
    /// <param name="validateOnStart">
    /// <c>false</c> for build-time OpenAPI generation and for the jobs host, where only some jobs need providers;
    /// options are then validated on first use.
    /// </param>
    /// <returns>The same collection.</returns>
    public static IServiceCollection AddProviderOptions(
        this IServiceCollection services, IConfiguration configuration, bool validateOnStart = true)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        services.AddValidated<PlaidOptions>(configuration.GetSection(PlaidOptions.Section), validateOnStart);
        services.AddValidated<CryptoOptions>(configuration.GetSection(CryptoOptions.Section), validateOnStart);
        services.AddSingleton<IValidateOptions<PlaidOptions>, PlaidOptionsValidator>();
        services.AddSingleton<IValidateOptions<CryptoOptions>, CryptoOptionsValidator>();
        return services;
    }

    private static void AddValidated<TOptions>(this IServiceCollection services, IConfigurationSection section, bool validateOnStart)
        where TOptions : class
    {
        var builder = services.AddOptions<TOptions>().Bind(section).ValidateDataAnnotations();
        if (validateOnStart)
        {
            builder.ValidateOnStart();
        }
    }
}
