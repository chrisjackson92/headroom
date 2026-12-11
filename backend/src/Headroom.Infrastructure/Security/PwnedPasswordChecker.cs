// SECURITY-CRITICAL: requires independent review
// Breached-password check against the Pwned Passwords range API (CON-001 §2.5). Only the first 5 hex characters
// of the SHA-1 hash leave the process; the match is made here against the returned suffixes.
// Failure mode: if HIBP cannot be reached the password is accepted and a warning is logged (fail open).
using System.Security.Cryptography;
using System.Text;
using Headroom.Application.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Headroom.Infrastructure.Security;

/// <summary>k-anonymity range lookup.</summary>
/// <param name="client">Client whose base address is the range API.</param>
/// <param name="logger">Logger.</param>
public sealed partial class PwnedPasswordChecker(HttpClient client, ILogger<PwnedPasswordChecker> logger)
    : IPwnedPasswordChecker
{
    private const int PrefixLength = 5;

    /// <summary>The range API.</summary>
    public static readonly Uri BaseAddress = new("https://api.pwnedpasswords.com/");

    /// <inheritdoc />
    public async Task<bool> IsBreachedAsync(string password, CancellationToken cancellationToken)
    {
        var hash = RangeHash(password);
        var suffix = hash[PrefixLength..];
        try
        {
            var range = await client.GetStringAsync(
                new Uri($"range/{hash[..PrefixLength]}", UriKind.Relative), cancellationToken);

            // Lines are "SUFFIX:COUNT". A count of 0 is a padding entry (Add-Padding header), not a breach.
            return range.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(line => line.Split(':'))
                .Any(p => p.Length == 2 && p[1] != "0" && p[0].Equals(suffix, StringComparison.OrdinalIgnoreCase));
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            // Any failure, including a resilience timeout or open circuit. The type only: no request details.
            LogUnavailable(logger, ex.GetType().Name);
            return false;
        }
    }

    private static string RangeHash(string password)
    {
        // REASON: the Pwned Passwords range protocol is defined over SHA-1. The hash is only a lookup key and is
        // never stored or used to verify a password (Identity's hasher does that). REF: EVO-005
#pragma warning disable CA5350, S4790
        return Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(password)));
#pragma warning restore CA5350, S4790
    }

    [LoggerMessage(EventId = 3001, Level = LogLevel.Warning,
        Message = "Breached-password check unavailable ({ErrorType}); accepting the password")]
    private static partial void LogUnavailable(ILogger logger, string errorType);
}

/// <summary>Registration of the breached-password check.</summary>
public static class PwnedPasswordSetup
{
    /// <summary>Adds the typed client with short timeouts so sign-up never hangs on HIBP.</summary>
    /// <param name="services">Services.</param>
    /// <returns>The client builder.</returns>
    public static IHttpClientBuilder AddPwnedPasswordCheck(this IServiceCollection services)
    {
        var builder = services.AddHttpClient<IPwnedPasswordChecker, PwnedPasswordChecker>(client =>
        {
            client.BaseAddress = PwnedPasswordChecker.BaseAddress;
            client.DefaultRequestHeaders.Add("User-Agent", "Headroom");
            client.DefaultRequestHeaders.Add("Add-Padding", "true");
        });
        builder.AddStandardResilienceHandler(o =>
        {
            o.AttemptTimeout.Timeout = TimeSpan.FromSeconds(2);
            o.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(5);
            o.Retry.MaxRetryAttempts = 1;
        });
        return builder;
    }
}
