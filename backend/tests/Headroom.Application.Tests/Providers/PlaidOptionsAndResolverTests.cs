// T-037 acceptance: Plaid:Sandbox:* options are required and validated on start (EVO-004 item 3); production is
// optional and answers real_linking_disabled when not configured.
using Headroom.Application.Abstractions;
using Headroom.Application.Exceptions;
using Headroom.Domain.Common;
using Headroom.Infrastructure.Configuration;
using Headroom.Infrastructure.Providers.Fake;
using Headroom.Infrastructure.Providers.Plaid;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Headroom.Application.Tests.Providers;

/// <summary>Tests of <see cref="PlaidOptionsValidator"/>, option registration and <see cref="IAccountProviderResolver"/>.</summary>
public sealed class PlaidOptionsAndResolverTests
{
    private static readonly PlaidOptionsValidator Validator = new();

    /// <summary>Missing sandbox credentials fail with a message that names the keys but no values.</summary>
    [Fact]
    public void SandboxCredentialsAreRequired()
    {
        var result = Validator.Validate(null, new PlaidOptions());

        result.Failed.ShouldBeTrue();
        result.FailureMessage.ShouldContain("Plaid:Sandbox:ClientId");
        Validator.Validate(null, Options("id", null)).Failed.ShouldBeTrue();
        Validator.Validate(null, Options(" ", "secret")).Failed.ShouldBeTrue();
        Validator.Validate(null, Options("id", "secret")).Succeeded.ShouldBeTrue();
    }

    /// <summary>Production credentials are optional but must be complete.</summary>
    [Fact]
    public void ProductionCredentialsAreAllOrNothing()
    {
        var half = Options("id", "secret");
        half.Production.ClientId = "prod-id";
        Validator.Validate(null, half).Failed.ShouldBeTrue();

        half.Production.Secret = "prod-secret";
        Validator.Validate(null, half).Succeeded.ShouldBeTrue();
    }

    /// <summary>Starting the host without sandbox keys fails fast; with keys it starts.</summary>
    /// <returns>A task.</returns>
    [Fact]
    public async Task HostFailsFastWithoutSandboxKeys()
    {
        var missing = Build(new Dictionary<string, string?>());
        var failure = await Should.ThrowAsync<OptionsValidationException>(() => missing.StartAsync(TestContext.Current.CancellationToken));
        failure.Message.ShouldContain("Plaid:Sandbox:ClientId");

        using var ok = Build(new Dictionary<string, string?> { ["Plaid:Sandbox:ClientId"] = "id", ["Plaid:Sandbox:Secret"] = "secret" });
        await ok.StartAsync(TestContext.Current.CancellationToken);
        await ok.StopAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>The resolver serves sandbox, refuses production without credentials, and serves it once configured.</summary>
    [Fact]
    public void ResolverGatesProductionOnConfiguration()
    {
        var sandboxOnly = Resolver(production: false);
        sandboxOnly.Resolve(ProviderCode.Plaid, ProviderEnvironment.Sandbox).Code.ShouldBe(ProviderCode.Plaid);
        var refused = Should.Throw<ForbiddenException>(() => sandboxOnly.Resolve(ProviderCode.Plaid, ProviderEnvironment.Production));
        refused.Code.ShouldBe(ErrorCodes.RealLinkingDisabled);
        Should.Throw<BadRequestException>(() => sandboxOnly.Resolve(ProviderCode.Schwab, ProviderEnvironment.Sandbox));

        Resolver(production: true).Resolve(ProviderCode.Plaid, ProviderEnvironment.Production).Code.ShouldBe(ProviderCode.Plaid);
    }

    /// <summary>The scripted provider stands in for both environments, and can model an unconfigured production.</summary>
    [Fact]
    public void FakeProviderResolvesLikeTheRealOne()
    {
        var services = new ServiceCollection();
        var fake = new FakeAccountProvider();
        services.AddSingleton<IAccountProviderResolver, PlaidProviderResolver>().AddFakeAccountProvider(fake);
        using var provider = services.BuildServiceProvider();

        var resolver = provider.GetRequiredService<IAccountProviderResolver>();
        resolver.Resolve(ProviderCode.Plaid, ProviderEnvironment.Production).ShouldBeSameAs(fake);
        fake.ProductionConfigured = false;
        Should.Throw<ForbiddenException>(() => resolver.Resolve(ProviderCode.Plaid, ProviderEnvironment.Production))
            .Code.ShouldBe(ErrorCodes.RealLinkingDisabled);
        fake.ResolvedEnvironments.ShouldBe([ProviderEnvironment.Production, ProviderEnvironment.Production]);
    }

    private static PlaidOptions Options(string? clientId, string? secret) => new()
    {
        Sandbox = new PlaidCredentials { ClientId = clientId, Secret = secret },
    };

    private static IAccountProviderResolver Resolver(bool production)
    {
        var options = Options("id", "secret");
        options.WebhookUrl = "https://headroom.test/api/webhooks/plaid";
        if (production)
        {
            options.Production = new PlaidCredentials { ClientId = "prod-id", Secret = "prod-secret" };
        }

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(Microsoft.Extensions.Options.Options.Create(options));
        services.AddPlaidProvider();
        return services.BuildServiceProvider().GetRequiredService<IAccountProviderResolver>();
    }

    private static IHost Build(Dictionary<string, string?> settings)
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { EnvironmentName = Environments.Development });
        builder.Logging.ClearProviders();
        builder.Configuration.Sources.Clear();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>(settings)
        {
            ["Plaid:WebhookUrl"] = "https://headroom.test/api/webhooks/plaid",
            ["Crypto:LocalDevKek"] = Convert.ToBase64String(new byte[32]),
        });
        builder.Services.AddProviderOptions(builder.Configuration);
        return builder.Build();
    }
}
