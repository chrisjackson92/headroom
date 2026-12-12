// Test double for Plaid's webhook signing (BLU-003 §9). It holds a throwaway EC P-256 key generated per instance, so
// nothing here is a secret. The application never registers it; only tests do.
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Headroom.Infrastructure.Providers.Plaid;
using Microsoft.Extensions.DependencyInjection;

namespace Headroom.Infrastructure.Providers.Fake;

/// <summary>Signs webhook bodies like Plaid and serves the matching verification key.</summary>
public sealed class FakeWebhookSigner : IWebhookKeySource, IDisposable
{
    private readonly ECDsa _key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
    private readonly Lock _gate = new();

    /// <summary>The <c>kid</c> this signer uses.</summary>
    public string KeyId { get; } = "fake-key-" + Guid.NewGuid().ToString("N")[..8];

    /// <summary>When set, the key is reported as retired at this instant.</summary>
    public DateTimeOffset? KeyExpiredAt { get; set; }

    /// <summary>Number of key lookups served.</summary>
    public int Fetches { get; private set; }

    /// <summary>A signature made by a different key, for forgery tests.</summary>
    /// <param name="body">Body.</param>
    /// <param name="issuedAt">Unix seconds.</param>
    /// <returns>The JWT.</returns>
    public string SignWithOtherKey(ReadOnlyMemory<byte> body, long issuedAt)
    {
        using var other = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        return Build(other, "ES256", KeyId, issuedAt, Hash(body));
    }

    /// <summary>Signs <paramref name="body"/> as Plaid would.</summary>
    /// <param name="body">The exact request body.</param>
    /// <param name="issuedAt">Unix seconds.</param>
    /// <param name="algorithm">The <c>alg</c> header to claim.</param>
    /// <param name="bodyHash">Override for the signed body hash (mismatch tests).</param>
    /// <returns>The JWT.</returns>
    public string Sign(ReadOnlyMemory<byte> body, long issuedAt, string algorithm = "ES256", string? bodyHash = null) =>
        Build(_key, algorithm, KeyId, issuedAt, bodyHash ?? Hash(body));

    /// <inheritdoc />
    public Task<WebhookVerificationKey?> GetKeyAsync(string keyId, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            Fetches++;
        }

        if (!string.Equals(keyId, KeyId, StringComparison.Ordinal))
        {
            return Task.FromResult<WebhookVerificationKey?>(null);
        }

        var point = _key.ExportParameters(false).Q;
        return Task.FromResult<WebhookVerificationKey?>(new WebhookVerificationKey(point.X!, point.Y!, KeyExpiredAt));
    }

    /// <inheritdoc />
    public void Dispose() => _key.Dispose();

    private static string Hash(ReadOnlyMemory<byte> body) => Convert.ToHexStringLower(SHA256.HashData(body.Span));

    private static string Build(ECDsa key, string algorithm, string keyId, long issuedAt, string bodyHash)
    {
        var header = Base64Url(JsonSerializer.SerializeToUtf8Bytes(new { alg = algorithm, kid = keyId, typ = "JWT" }));
        var payload = Base64Url(JsonSerializer.SerializeToUtf8Bytes(new { iat = issuedAt, request_body_sha256 = bodyHash }));
        var signed = $"{header}.{payload}";
        var signature = key.SignData(Encoding.ASCII.GetBytes(signed), HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
        return $"{signed}.{Base64Url(signature)}";
    }

    private static string Base64Url(byte[] value) => Convert.ToBase64String(value).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}

/// <summary>Registration of the fake signer for tests.</summary>
public static class FakeWebhookSignerSetup
{
    /// <summary>Makes the real verifier trust <paramref name="signer"/>'s key.</summary>
    /// <param name="services">Service collection.</param>
    /// <param name="signer">The signer the test controls.</param>
    /// <returns>The same collection.</returns>
    public static IServiceCollection AddFakeWebhookSigner(this IServiceCollection services, FakeWebhookSigner signer)
    {
        ArgumentNullException.ThrowIfNull(signer);
        services.AddSingleton<IWebhookKeySource>(signer);
        return services;
    }
}
