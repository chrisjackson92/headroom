using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Serilog.Core;

namespace Headroom.Api.Tests.TestSupport;

/// <summary>
/// The real API host in environment "Testing" with in-memory configuration (no user-secrets, no files), the
/// test controllers in this assembly, a capturing log sink, and a fixed socket IP for forwarded-header tests.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    /// <summary>The socket address every test request appears to come from (the "proxy").</summary>
    public static readonly IPAddress SocketAddress = IPAddress.Parse("10.1.2.3");

    /// <summary>Connection string that can never connect (port 1); nothing at startup touches the database.</summary>
    public const string UnreachableDatabase =
        "Host=127.0.0.1;Port=1;Database=headroom;Username=headroom;Password=not-a-secret;Timeout=2";

    private readonly Dictionary<string, string?> _settings = new(StringComparer.OrdinalIgnoreCase)
    {
        ["ConnectionStrings:Headroom"] = UnreachableDatabase,
        ["Crypto:LocalDevKek"] = Convert.ToBase64String(new byte[32]),
        ["Plaid:Sandbox:ClientId"] = "test-client-id",
        ["Plaid:Sandbox:Secret"] = "test-secret",
        ["Sync:WorkerEnabled"] = "false",
        ["Plaid:WebhookUrl"] = "http://localhost/api/webhooks/plaid",
        ["Email:Provider"] = "smtp",
        ["Email:From"] = "no-reply@headroom.test",
        ["App:PublicBaseUrl"] = "http://localhost",
    };

    /// <summary>Creates the factory.</summary>
    /// <param name="overrides">Settings to add or replace; a <c>null</c> value removes the key.</param>
    /// <param name="webRoot">Optional web root (SPA fallback tests).</param>
    /// <param name="includeTestEndpoints">Add the test-only controllers (off for the OpenAPI drift test).</param>
    /// <param name="configureServices">Service overrides applied after the application's registrations.</param>
    public ApiFactory(
        IReadOnlyDictionary<string, string?>? overrides = null,
        string? webRoot = null,
        bool includeTestEndpoints = true,
        Action<IServiceCollection>? configureServices = null)
    {
        ConfigureTestServices = configureServices;
        IncludeTestEndpoints = includeTestEndpoints;
        foreach (var (key, value) in overrides ?? new Dictionary<string, string?>())
        {
            _settings[key] = value;
        }

        WebRoot = webRoot;
    }

    /// <summary>Every log event written by the host.</summary>
    public CapturedLogs Logs { get; } = new();

    private string? WebRoot { get; }

    private bool IncludeTestEndpoints { get; }

    private Action<IServiceCollection>? ConfigureTestServices { get; }

    /// <summary>A client holding an antiforgery token, for tests that post to the test endpoints.</summary>
    /// <returns>The client.</returns>
    public async Task<HttpClient> CreateCsrfClientAsync()
    {
        var client = CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        using var response = await client.GetAsync(new Uri("/api/auth/csrf", UriKind.Relative), TestContext.Current.CancellationToken);
        var cookies = response.Headers.GetValues("Set-Cookie").Select(v => v.Split(';')[0]).ToList();
        var token = cookies.Single(c => c.StartsWith("XSRF-TOKEN=", StringComparison.Ordinal)).Split('=', 2)[1];
        client.DefaultRequestHeaders.Add("Cookie", string.Join("; ", cookies));
        client.DefaultRequestHeaders.Add("X-XSRF-TOKEN", Uri.UnescapeDataString(token));
        return client;
    }

    /// <inheritdoc />
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        if (WebRoot is not null)
        {
            builder.UseSetting(WebHostDefaults.WebRootKey, WebRoot);
        }

        var settings = _settings.Where(kv => kv.Value is not null).ToDictionary();
        builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(settings));
        builder.ConfigureTestServices(services =>
        {
            // Antiforgery needs data protection; without a database, keys must not come from one.
            if (_settings["ConnectionStrings:Headroom"] == UnreachableDatabase)
            {
                services.AddSingleton<IDataProtectionProvider>(new EphemeralDataProtectionProvider());
            }

            ConfigureTestServices?.Invoke(services);
            if (IncludeTestEndpoints)
            {
                services.AddControllers().AddApplicationPart(typeof(ApiFactory).Assembly);
            }

            services.AddSingleton(Logs);
            services.AddSingleton<ILogEventSink>(Logs);
            services.AddTransient<IStartupFilter, FixedSocketAddressStartupFilter>();
        });
    }

    private sealed class FixedSocketAddressStartupFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((context, nextMiddleware) =>
            {
                context.Connection.RemoteIpAddress = SocketAddress;
                return nextMiddleware(context);
            });
            next(app);
        };
    }
}
