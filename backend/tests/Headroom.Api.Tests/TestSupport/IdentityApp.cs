using System.Collections.Concurrent;
using System.Net;
using System.Text.RegularExpressions;
using Headroom.Application.Abstractions;
using Headroom.Domain.Entities;
using Headroom.Infrastructure.Email;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace Headroom.Api.Tests.TestSupport;

/// <summary>
/// The API over a real database with a controllable clock, captured email and a fake breach check. Identity's own
/// token providers and authenticator still read the system clock, so the fake clock starts at the real time.
/// </summary>
public sealed partial class IdentityApp : IAsyncDisposable
{
    /// <summary>A password that satisfies the policy.</summary>
    public const string Password = "correct horse battery staple";

    private readonly ApiDatabase _database;
    private readonly ApiFactory _factory;

    /// <summary>Starts the app.</summary>
    /// <param name="database">Shared database.</param>
    /// <param name="configure">Extra service overrides.</param>
    public IdentityApp(ApiDatabase database, Action<IServiceCollection>? configure = null)
    {
        _database = database;
        _factory = new ApiFactory(
            new Dictionary<string, string?>
            {
                ["ConnectionStrings:Headroom"] = database.ConnectionString,
                ["Security:TrustedProxyNetworks:0"] = "10.0.0.0/8",
            },
            configureServices: services =>
            {
                services.AddSingleton<TimeProvider>(Clock);
                services.AddSingleton<IEmailOutbox>(Mail);
                services.AddSingleton<IPwnedPasswordChecker>(Breaches);
                configure?.Invoke(services);
            });
    }

    /// <summary>The application clock.</summary>
    public FakeTimeProvider Clock { get; } = new(TimeProvider.System.GetUtcNow());

    /// <summary>Everything queued for sending.</summary>
    public CapturingOutbox Mail { get; } = new();

    /// <summary>The breach list.</summary>
    public FakeBreachList Breaches { get; } = new();

    /// <summary>Captured log events.</summary>
    public CapturedLogs Logs => _factory.Logs;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    /// <summary>A new browser with an empty cookie jar.</summary>
    /// <returns>The browser.</returns>
    public Browser NewBrowser() => new(_factory.CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),
        HandleCookies = false,
        AllowAutoRedirect = false,
    }));

    /// <summary>A database context for the given query-filter user.</summary>
    /// <param name="userId">User.</param>
    /// <returns>The context.</returns>
    public Headroom.Infrastructure.Persistence.AppDbContext Db(Guid? userId = null) => _database.CreateContext(userId);

    /// <summary>A unique address.</summary>
    /// <returns>The email.</returns>
    public static string NewEmail() => $"u{Guid.NewGuid():N}@example.test";

    /// <summary>Registers and confirms an account through the API.</summary>
    /// <returns>Email and user ID.</returns>
    public async Task<(string Email, Guid UserId)> CreateUserAsync()
    {
        var email = NewEmail();
        using var browser = NewBrowser();
        using var registered = await browser.PostAsync(
            "/api/auth/register", new { email, password = Password, displayName = "Test User", timeZone = "Europe/Berlin" });
        registered.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        var query = LinkQuery(Mail.LastTo(email));
        var userId = Guid.Parse(query["userId"]);
        using var confirmed = await browser.PostAsync("/api/auth/confirm-email", new { userId, token = query["token"] });
        confirmed.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        return (email, userId);
    }

    /// <summary>Signs a new browser in with the standard password.</summary>
    /// <param name="email">Account.</param>
    /// <returns>The signed-in browser.</returns>
    public async Task<Browser> SignInAsync(string email)
    {
        var browser = NewBrowser();
        using var response = await LoginAsync(browser, email);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return browser;
    }

    /// <summary>The password step.</summary>
    /// <param name="browser">Browser.</param>
    /// <param name="email">Email.</param>
    /// <param name="password">Password.</param>
    /// <returns>The response.</returns>
    public static Task<HttpResponseMessage> LoginAsync(Browser browser, string email, string password = Password)
    {
        ArgumentNullException.ThrowIfNull(browser);
        return browser.PostAsync("/api/auth/login", new { email, password });
    }

    /// <summary>The user's stored row.</summary>
    /// <param name="userId">User.</param>
    /// <returns>The row.</returns>
    public async Task<Headroom.Infrastructure.Persistence.Identity.User> UserRowAsync(Guid userId)
    {
        await using var db = Db();
        return await db.Users.AsNoTracking().SingleAsync(u => u.Id == userId, Token);
    }

    /// <summary>The user's audit rows, oldest first.</summary>
    /// <param name="userId">User.</param>
    /// <returns>Rows.</returns>
    public async Task<List<AuditEvent>> AuditAsync(Guid userId)
    {
        await using var db = Db(userId);
        return await db.AuditEvents.AsNoTracking().OrderBy(e => e.CreatedAt).ThenBy(e => e.Id).ToListAsync(Token);
    }

    /// <summary>Query parameters of the link in a message.</summary>
    /// <param name="message">Message.</param>
    /// <returns>Decoded parameters.</returns>
    public static Dictionary<string, string> LinkQuery(EmailMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);
        var link = new Uri(Link().Match(message.TextBody).Value);
        return link.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Select(p => p.Split('=', 2))
            .ToDictionary(p => p[0], p => Uri.UnescapeDataString(p[1]), StringComparer.Ordinal);
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync() => _factory.DisposeAsync();

    [GeneratedRegex(@"https?://\S+", RegexOptions.None, 1000)]
    private static partial Regex Link();
}

/// <summary>Records queued mail.</summary>
public sealed class CapturingOutbox : IEmailOutbox
{
    private readonly ConcurrentQueue<EmailMessage> _messages = new();

    /// <inheritdoc />
    public void Enqueue(EmailMessage message) => _messages.Enqueue(message);

    /// <summary>Messages to one address, oldest first.</summary>
    /// <param name="email">Recipient.</param>
    /// <returns>Messages.</returns>
    public IReadOnlyList<EmailMessage> To(string email) =>
        _messages.Where(m => m.To.Equals(email, StringComparison.OrdinalIgnoreCase)).ToList();

    /// <summary>The newest message to an address.</summary>
    /// <param name="email">Recipient.</param>
    /// <returns>The message.</returns>
    public EmailMessage LastTo(string email) => To(email)[^1];
}

/// <summary>Treats the listed passwords as breached.</summary>
public sealed class FakeBreachList : IPwnedPasswordChecker
{
    /// <summary>The one breached password.</summary>
    public const string Breached = "password-in-a-breach";

    /// <inheritdoc />
    public Task<bool> IsBreachedAsync(string password, CancellationToken cancellationToken) =>
        Task.FromResult(password == Breached);
}
