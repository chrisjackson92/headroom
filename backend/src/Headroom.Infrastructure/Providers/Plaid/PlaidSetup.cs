// SECURITY-CRITICAL: requires independent review
// Plaid wiring (BLU-003 §5 "Environments"): one client per configured environment, both on the shared resilient
// HttpClient named "PlaidClient" (the name Going.Plaid asks the factory for). Production is registered only when its
// credentials exist; until SPR-008 they do not, so the production path answers real_linking_disabled.
// The SDK logger is a null logger on purpose: the SDK can include request data in its own log lines, and tokens must
// never be logged (GOV-003 §15). PlaidProvider logs error type, code and request ID only.
using Going.Plaid;
using Headroom.Application.Abstractions;
using Headroom.Application.Exceptions;
using Headroom.Domain.Common;
using Headroom.Infrastructure.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using PlaidOptions = Headroom.Infrastructure.Configuration.PlaidOptions;

namespace Headroom.Infrastructure.Providers.Plaid;

/// <summary>Registration of the Plaid adapter.</summary>
public static class PlaidSetup
{
    /// <summary>Name Going.Plaid requests from <see cref="IHttpClientFactory"/>.</summary>
    internal const string HttpClientName = "PlaidClient";

    private static readonly TimeSpan AttemptTimeout = TimeSpan.FromSeconds(20);
    private static readonly TimeSpan TotalTimeout = TimeSpan.FromSeconds(70);
    private static readonly TimeSpan BreakerSampling = TimeSpan.FromSeconds(60);

    /// <summary>
    /// Registers <see cref="IAccountProviderResolver"/> with the Plaid adapters and their resilience pipeline
    /// (retry with jitter, circuit breaker, timeout). Requires <see cref="PlaidOptions"/>.
    /// </summary>
    /// <param name="services">Service collection.</param>
    /// <returns>The same collection.</returns>
    public static IServiceCollection AddPlaidProvider(this IServiceCollection services)
    {
        services.AddHttpClient(HttpClientName).AddStandardResilienceHandler(o =>
        {
            o.AttemptTimeout.Timeout = AttemptTimeout;
            o.TotalRequestTimeout.Timeout = TotalTimeout;
            o.CircuitBreaker.SamplingDuration = BreakerSampling;
        });
        services.AddSingleton<IAccountProviderResolver, PlaidProviderResolver>();
        services.AddSingleton<IProviderWebhookUrl, PlaidWebhookUrl>();
        services.AddSingleton<IWebhookKeySource, PlaidWebhookKeySource>();
        services.AddSingleton<IWebhookVerifier, PlaidWebhookVerifier>();
        return services;
    }
}

/// <summary>Chooses the Plaid adapter for an environment.</summary>
internal sealed class PlaidProviderResolver(
    IOptions<PlaidOptions> options,
    IHttpClientFactory httpClients,
    ILoggerFactory loggers) : IAccountProviderResolver
{
    private readonly Lazy<PlaidProvider> _sandbox = new(() => Create(options.Value.Sandbox, ProviderEnvironment.Sandbox, httpClients, loggers)!);
    private readonly Lazy<PlaidProvider?> _production = new(() => Create(options.Value.Production, ProviderEnvironment.Production, httpClients, loggers));

    /// <inheritdoc />
    public IAccountProvider Resolve(ProviderCode provider, ProviderEnvironment environment)
    {
        if (provider != ProviderCode.Plaid)
        {
            throw new BadRequestException("Only Plaid is available.");
        }

        return environment switch
        {
            ProviderEnvironment.Sandbox => _sandbox.Value,
            _ => _production.Value
                ?? throw new ForbiddenException("Linking real accounts is not enabled.", ErrorCodes.RealLinkingDisabled),
        };
    }

    private static PlaidProvider? Create(
        PlaidCredentials credentials, ProviderEnvironment environment, IHttpClientFactory httpClients, ILoggerFactory loggers)
    {
        if (string.IsNullOrWhiteSpace(credentials.ClientId) || string.IsNullOrWhiteSpace(credentials.Secret))
        {
            return null;
        }

        var plaidEnvironment = environment == ProviderEnvironment.Production
            ? Going.Plaid.Environment.Production
            : Going.Plaid.Environment.Sandbox;
        var client = new PlaidClient(
            plaidEnvironment,
            credentials.ClientId,
            credentials.Secret,
            null,
            httpClients,
            NullLogger<PlaidClient>.Instance,
            ApiVersion.v20200914);
        return new PlaidProvider(client, environment.ToString().ToLowerInvariant(), loggers.CreateLogger<PlaidProvider>());
    }
}

/// <summary>The configured Plaid webhook URL, or none.</summary>
internal sealed class PlaidWebhookUrl(IOptions<PlaidOptions> options) : IProviderWebhookUrl
{
    /// <inheritdoc />
    public string? Value => string.IsNullOrWhiteSpace(options.Value.WebhookUrl) ? null : options.Value.WebhookUrl;
}
