// SECURITY-CRITICAL: requires independent review
// Fetches webhook verification keys from Plaid (/webhook_verification_key/get). Sandbox first, then production when
// it is configured: a key ID belongs to exactly one environment, and Plaid answers "unknown" for the other.
// Only the public key is read; errors are logged by type and code, never the response.
using System.Net;
using Going.Plaid;
using Going.Plaid.WebhookVerificationKey;
using Headroom.Application.Exceptions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using PlaidOptions = Headroom.Infrastructure.Configuration.PlaidOptions;

namespace Headroom.Infrastructure.Providers.Plaid;

/// <summary>Plaid implementation of <see cref="IWebhookKeySource"/>.</summary>
internal sealed partial class PlaidWebhookKeySource(
    IOptions<PlaidOptions> options, IHttpClientFactory httpClients, ILogger<PlaidWebhookKeySource> logger) : IWebhookKeySource
{
    private readonly Lazy<IReadOnlyList<PlaidClient>> _clients = new(() => CreateClients(options.Value, httpClients));

    /// <inheritdoc />
    public async Task<WebhookVerificationKey?> GetKeyAsync(string keyId, CancellationToken cancellationToken)
    {
        foreach (var client in _clients.Value)
        {
            WebhookVerificationKeyGetResponse response;
            try
            {
                response = await client.WebhookVerificationKeyGetAsync(new WebhookVerificationKeyGetRequest { KeyId = keyId })
                    .WaitAsync(cancellationToken);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException
                or System.Text.Json.JsonException or Polly.CircuitBreaker.BrokenCircuitException or Polly.Timeout.TimeoutRejectedException)
            {
                cancellationToken.ThrowIfCancellationRequested();
                LogUnavailable(logger, ex.GetType().Name);
                throw new ProviderUnavailableException("The bank connection service is unavailable. Try again later.", ex);
            }

            if (response.IsSuccessStatusCode && response.Key is { X: not null, Y: not null } key)
            {
                return new WebhookVerificationKey(
                    FromBase64Url(key.X), FromBase64Url(key.Y), key.ExpiredAt is { } expired ? DateTimeOffset.FromUnixTimeSeconds(expired) : null);
            }

            if (response.StatusCode is HttpStatusCode.InternalServerError or HttpStatusCode.ServiceUnavailable or HttpStatusCode.TooManyRequests)
            {
                LogUnavailable(logger, response.StatusCode.ToString());
                throw new ProviderUnavailableException("The bank connection service is unavailable. Try again later.");
            }
        }

        return null;
    }

    private static List<PlaidClient> CreateClients(PlaidOptions options, IHttpClientFactory httpClients)
    {
        var clients = new List<PlaidClient>();
        Add(clients, options.Sandbox, Going.Plaid.Environment.Sandbox, httpClients);
        Add(clients, options.Production, Going.Plaid.Environment.Production, httpClients);
        return clients;
    }

    private static void Add(List<PlaidClient> clients, Configuration.PlaidCredentials credentials, Going.Plaid.Environment environment, IHttpClientFactory httpClients)
    {
        if (!string.IsNullOrWhiteSpace(credentials.ClientId) && !string.IsNullOrWhiteSpace(credentials.Secret))
        {
            clients.Add(new PlaidClient(
                environment, credentials.ClientId, credentials.Secret, null, httpClients, NullLogger<PlaidClient>.Instance, ApiVersion.v20200914));
        }
    }

    private static byte[] FromBase64Url(string value)
    {
        var padded = value.Replace('-', '+').Replace('_', '/');
        return Convert.FromBase64String(padded.PadRight(padded.Length + ((4 - (padded.Length % 4)) % 4), '='));
    }

    [LoggerMessage(EventId = 5502, Level = LogLevel.Warning, Message = "Could not fetch a Plaid webhook verification key: {Reason}")]
    private static partial void LogUnavailable(ILogger logger, string reason);
}
