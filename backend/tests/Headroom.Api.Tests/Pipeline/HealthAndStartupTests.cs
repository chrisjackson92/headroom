using System.Net;
using Headroom.Api.Tests.TestSupport;
using Microsoft.Extensions.Options;
using Testcontainers.PostgreSql;

namespace Headroom.Api.Tests.Pipeline;

/// <summary>Health endpoints (CON-002 §14) and fail-fast configuration (BLU-003 §10), SPR-001-BE T-005.</summary>
public sealed class HealthAndStartupTests
{
    /// <summary>Liveness does not depend on the database.</summary>
    [Fact]
    public async Task LiveIs200EvenWhenDatabaseIsDown()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        using var response = await client.GetAsync(new Uri("/health/live", UriKind.Relative), TestContext.Current.CancellationToken);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    /// <summary>Readiness is 503 when the database is unreachable.</summary>
    [Fact]
    public async Task ReadyIs503WhenDatabaseIsDown()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        using var response = await client.GetAsync(new Uri("/health/ready", UriKind.Relative), TestContext.Current.CancellationToken);
        response.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
    }

    /// <summary>Readiness is 200 against a real PostgreSQL.</summary>
    [Fact]
    public async Task ReadyIs200WhenDatabaseIsUp()
    {
        await using var postgres = new PostgreSqlBuilder("postgres:16").Build();
        await postgres.StartAsync(TestContext.Current.CancellationToken);
        await using var factory = new ApiFactory(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Headroom"] = postgres.GetConnectionString(),
        });
        using var client = factory.CreateClient();
        using var response = await client.GetAsync(new Uri("/health/ready", UriKind.Relative), TestContext.Current.CancellationToken);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    /// <summary>A missing connection string stops startup with a message naming the key.</summary>
    [Fact]
    public async Task MissingConnectionStringFailsStartupNamingTheKey()
    {
        await using var factory = new ApiFactory(new Dictionary<string, string?> { ["ConnectionStrings:Headroom"] = null });
        var exception = Should.Throw<OptionsValidationException>(() => factory.CreateClient());
        exception.Message.ShouldContain("ConnectionStrings:Headroom");
    }

    /// <summary>A malformed local KEK stops startup.</summary>
    [Fact]
    public async Task InvalidLocalKekFailsStartup()
    {
        await using var factory = new ApiFactory(new Dictionary<string, string?> { ["Crypto:LocalDevKek"] = "too-short" });
        var exception = Should.Throw<OptionsValidationException>(() => factory.CreateClient());
        exception.Message.ShouldContain("Crypto:LocalDevKek");
    }
}
