// SECURITY-CRITICAL: requires independent review
// Optional live Plaid Sandbox round trip: link -> sync -> remove (T-037 acceptance, BLU-003 §9 "Provider (optional,
// nightly)"). It runs only when sandbox keys are configured (user-secrets Plaid:Sandbox:ClientId / Secret, or the
// environment variables Plaid__Sandbox__ClientId / Plaid__Sandbox__Secret in a nightly CI job) and is SKIPPED, not
// failed, without them, so CI stays green with fakes. It prints nothing about the keys.
using Going.Plaid;
using Headroom.Application.Abstractions;
using Headroom.Domain.Common;
using Headroom.Infrastructure.Configuration;
using Headroom.Infrastructure.Providers.Plaid;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Headroom.Application.Tests.Providers;

/// <summary>Live Sandbox round trip against Plaid; skipped without keys.</summary>
public sealed class PlaidSandboxLiveTests
{
    private const string UserSecretsId = "headroom-dev-fbe086b9-e6dc-4672-b6f7-a399e222b11a";
    private const string SandboxInstitution = "ins_109508"; // First Platypus Bank
    private const int SyncAttempts = 10;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    /// <summary>Link a Sandbox institution, sync transactions with correct signs, then revoke the Item.</summary>
    /// <returns>A task.</returns>
    [Fact]
    public async Task LinkSyncRemoveRoundTrip()
    {
        var configuration = new ConfigurationBuilder().AddUserSecrets(UserSecretsId).AddEnvironmentVariables().Build();
        var clientId = configuration["Plaid:Sandbox:ClientId"];
        var secret = configuration["Plaid:Sandbox:Secret"];
        Assert.SkipWhen(string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(secret), "Plaid Sandbox keys are not configured.");

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(Options.Create(new Headroom.Infrastructure.Configuration.PlaidOptions
        {
            Sandbox = new PlaidCredentials { ClientId = clientId, Secret = secret },
            WebhookUrl = "https://headroom.test/api/webhooks/plaid",
        }));
        services.AddPlaidProvider();
        await using var provider = services.BuildServiceProvider();
        var plaid = provider.GetRequiredService<IAccountProviderResolver>().Resolve(ProviderCode.Plaid, ProviderEnvironment.Sandbox);

        var session = await plaid.CreateLinkSessionAsync(new LinkRequest(Guid.NewGuid(), null, null), Token);
        session.LinkToken.ShouldNotBeNullOrEmpty();

        var publicToken = await NewSandboxPublicTokenAsync(provider, clientId, secret);
        var link = await plaid.CompleteLinkAsync(new CompleteLinkRequest(publicToken), Token);
        link.ExternalItemId.ShouldNotBeNullOrEmpty();
        link.Accounts.ShouldNotBeEmpty();
        link.Accounts.ShouldContain(a => a.Classification == AccountClassification.Liability && a.CurrentBalance > 0);

        try
        {
            var added = await SyncUntilTransactionsAsync(plaid, link.Credential);
            added.ShouldContain(t => t.Description.Contains("McDonald", StringComparison.OrdinalIgnoreCase) && t.Amount < 0, "a purchase is an outflow");
            added.ShouldContain(t => t.Description.Contains("United Airlines", StringComparison.OrdinalIgnoreCase) && t.Amount > 0, "Plaid's sandbox credit is an inflow");
        }
        finally
        {
            await plaid.RevokeAsync(link.Credential, Token);
        }

        await plaid.RevokeAsync(link.Credential, Token); // revoking twice is fine
    }

    private static async Task<IReadOnlyList<ProviderTransaction>> SyncUntilTransactionsAsync(IAccountProvider plaid, ProviderCredential credential)
    {
        string? cursor = null;
        var added = new List<ProviderTransaction>();
        for (var attempt = 0; attempt < SyncAttempts && added.Count == 0; attempt++)
        {
            SyncBatch batch;
            do
            {
                batch = await plaid.SyncAsync(credential, cursor, Token);
                cursor = batch.NextCursor ?? cursor;
                added.AddRange(batch.Added);
            }
            while (batch.HasMore);

            if (added.Count == 0)
            {
                await Task.Delay(TimeSpan.FromSeconds(2), Token); // the Sandbox prepares transactions asynchronously
            }
        }

        return added;
    }

    private static async Task<string> NewSandboxPublicTokenAsync(IServiceProvider provider, string clientId, string secret)
    {
        var client = new PlaidClient(
            Going.Plaid.Environment.Sandbox,
            clientId,
            secret,
            null,
            provider.GetRequiredService<IHttpClientFactory>(),
            NullLogger<PlaidClient>.Instance,
            ApiVersion.v20200914);
        var created = await client.SandboxPublicTokenCreateAsync(new Going.Plaid.Sandbox.SandboxPublicTokenCreateRequest
        {
            InstitutionId = SandboxInstitution,
            InitialProducts = [Going.Plaid.Entity.Products.Transactions],
        });
        created.IsSuccessStatusCode.ShouldBeTrue("sandbox public token creation");
        return created.PublicToken;
    }
}
