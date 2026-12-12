// SECURITY-CRITICAL: requires independent review
// Verifies the Plaid-Verification JWT (BLU-003 §5, CON-001 §2.2). The signature is the ONLY authentication of an
// anonymous endpoint, so every check fails closed. Order matters: cheap structural checks first (so a flood of junk
// costs nothing), the key lookup only for a well-formed ES256 token, then signature, then freshness and body hash.
//   * alg must be exactly ES256 (never "none", never HMAC with a public key as secret).
//   * The verification key comes from Plaid by `kid` and is cached; unknown kids are cached negatively and key fetches
//     are rate-limited, because an attacker chooses the kid.
//   * iat must be within 5 minutes of now; request_body_sha256 must equal the SHA-256 of the raw body (constant time).
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Headroom.Application.Abstractions;
using Microsoft.Extensions.Logging;

namespace Headroom.Infrastructure.Providers.Plaid;

/// <summary>A Plaid webhook verification key (EC P-256).</summary>
/// <param name="X">Public X coordinate, big-endian.</param>
/// <param name="Y">Public Y coordinate, big-endian.</param>
/// <param name="ExpiredAt">When Plaid retired the key, or <c>null</c> while it is current.</param>
public sealed record WebhookVerificationKey(byte[] X, byte[] Y, DateTimeOffset? ExpiredAt);

/// <summary>Fetches verification keys from the provider.</summary>
public interface IWebhookKeySource
{
    /// <summary>Gets the key with the given ID.</summary>
    /// <param name="keyId">The JWT <c>kid</c>.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The key, or <c>null</c> when the provider does not know it.</returns>
    /// <exception cref="Headroom.Application.Exceptions.ProviderUnavailableException">The provider could not be reached.</exception>
    Task<WebhookVerificationKey?> GetKeyAsync(string keyId, CancellationToken cancellationToken);
}

/// <summary>ES256 JWT verification of Plaid webhooks.</summary>
public sealed partial class PlaidWebhookVerifier(IWebhookKeySource keys, TimeProvider time, ILogger<PlaidWebhookVerifier> logger) : IWebhookVerifier
{
    /// <summary>Allowed distance between <c>iat</c> and now (BLU-003 §5).</summary>
    public static readonly TimeSpan MaxAge = TimeSpan.FromMinutes(5);

    /// <summary>How long a found key is trusted without asking Plaid again.</summary>
    public static readonly TimeSpan KeyTtl = TimeSpan.FromHours(6);

    /// <summary>How long an unknown key ID is remembered as unknown.</summary>
    public static readonly TimeSpan UnknownKeyTtl = TimeSpan.FromMinutes(5);

    /// <summary>Most key fetches per minute; beyond it unknown keys are refused without asking Plaid.</summary>
    public const int MaxFetchesPerMinute = 10;

    private const int MaxCachedKeys = 256;
    private const int MaxTokenLength = 4096;
    private const int MaxKeyIdLength = 64;
    private const int CoordinateBytes = 32;
    private const int SignatureBytes = 64;

    private readonly Dictionary<string, (WebhookVerificationKey? Key, DateTimeOffset ValidUntil)> _cache = new(StringComparer.Ordinal);
    private readonly Queue<DateTimeOffset> _fetches = new();
    private readonly Lock _gate = new();

    /// <inheritdoc />
    public async Task<VerifiedWebhook?> VerifyAsync(string? token, ReadOnlyMemory<byte> body, CancellationToken cancellationToken)
    {
        if (!TrySplit(token, out var header, out var payload, out var signature, out var signedPart)
            || !IsEs256(header, out var keyId)
            || signature.Length != SignatureBytes)
        {
            return Reject("malformed token");
        }

        var key = await FindKeyAsync(keyId, cancellationToken);
        if (key is null)
        {
            return Reject("unknown key");
        }

        var now = time.GetUtcNow();
        if (key.ExpiredAt is { } expired && expired <= now)
        {
            return Reject("expired key");
        }

        if (!SignatureIsValid(key, signedPart, signature))
        {
            return Reject("bad signature");
        }

        if (!TryReadClaims(payload, out var issuedAt, out var claimedHash))
        {
            return Reject("bad claims");
        }

        var age = now - DateTimeOffset.FromUnixTimeSeconds(issuedAt);
        if (age > MaxAge || age < -MaxAge)
        {
            return Reject("stale");
        }

        var actualHash = Convert.ToHexStringLower(SHA256.HashData(body.Span));
        return CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(actualHash), Encoding.ASCII.GetBytes(claimedHash.ToLowerInvariant()))
            ? new VerifiedWebhook(actualHash, issuedAt)
            : Reject("body mismatch");
    }

    private static bool TrySplit(string? token, out byte[] header, out byte[] payload, out byte[] signature, out byte[] signedPart)
    {
        header = payload = signature = signedPart = [];
        if (string.IsNullOrEmpty(token) || token.Length > MaxTokenLength)
        {
            return false;
        }

        var parts = token.Split('.');
        if (parts.Length != 3 || parts.Any(p => p.Length == 0))
        {
            return false;
        }

        try
        {
            header = FromBase64Url(parts[0]);
            payload = FromBase64Url(parts[1]);
            signature = FromBase64Url(parts[2]);
        }
        catch (FormatException)
        {
            return false;
        }

        signedPart = Encoding.ASCII.GetBytes($"{parts[0]}.{parts[1]}");
        return true;
    }

    private static bool IsEs256(byte[] header, out string keyId)
    {
        keyId = string.Empty;
        try
        {
            using var document = JsonDocument.Parse(header);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object
                || !root.TryGetProperty("alg", out var alg) || alg.ValueKind != JsonValueKind.String
                || !string.Equals(alg.GetString(), "ES256", StringComparison.Ordinal)
                || !root.TryGetProperty("kid", out var kid) || kid.ValueKind != JsonValueKind.String)
            {
                return false;
            }

            keyId = kid.GetString() ?? string.Empty;
            return keyId.Length is > 0 and <= MaxKeyIdLength;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static bool TryReadClaims(byte[] payload, out long issuedAt, out string bodyHash)
    {
        issuedAt = 0;
        bodyHash = string.Empty;
        try
        {
            using var document = JsonDocument.Parse(payload);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object
                || !root.TryGetProperty("iat", out var iat) || !iat.TryGetInt64(out issuedAt)
                || !root.TryGetProperty("request_body_sha256", out var hash) || hash.ValueKind != JsonValueKind.String)
            {
                return false;
            }

            bodyHash = hash.GetString() ?? string.Empty;
            return bodyHash.Length == SHA256.HashSizeInBytes * 2;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static bool SignatureIsValid(WebhookVerificationKey key, byte[] signedPart, byte[] signature)
    {
        if (key.X.Length > CoordinateBytes || key.Y.Length > CoordinateBytes)
        {
            return false;
        }

        try
        {
            using var ecdsa = ECDsa.Create(new ECParameters
            {
                Curve = ECCurve.NamedCurves.nistP256,
                Q = new ECPoint { X = LeftPad(key.X), Y = LeftPad(key.Y) },
            });
            return ecdsa.VerifyData(signedPart, signature, HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
        }
        catch (CryptographicException)
        {
            return false; // a point that is not on the curve
        }
    }

    private static byte[] LeftPad(byte[] value) =>
        value.Length == CoordinateBytes ? value : [.. new byte[CoordinateBytes - value.Length], .. value];

    private static byte[] FromBase64Url(string value)
    {
        var padded = value.Replace('-', '+').Replace('_', '/');
        padded = padded.PadRight(padded.Length + ((4 - (padded.Length % 4)) % 4), '=');
        return Convert.FromBase64String(padded);
    }

    private async Task<WebhookVerificationKey?> FindKeyAsync(string keyId, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        lock (_gate)
        {
            if (_cache.TryGetValue(keyId, out var cached) && cached.ValidUntil > now)
            {
                return cached.Key;
            }

            while (_fetches.Count > 0 && now - _fetches.Peek() > TimeSpan.FromMinutes(1))
            {
                _fetches.Dequeue();
            }

            if (_fetches.Count >= MaxFetchesPerMinute)
            {
                return null; // an attacker picks kids; do not let them drive our Plaid traffic
            }

            _fetches.Enqueue(now);
        }

        var key = await keys.GetKeyAsync(keyId, cancellationToken);
        lock (_gate)
        {
            if (_cache.Count >= MaxCachedKeys)
            {
                foreach (var stale in _cache.Where(kv => kv.Value.ValidUntil <= now).Select(kv => kv.Key).ToList())
                {
                    _cache.Remove(stale);
                }
            }

            _cache[keyId] = (key, now + (key is null ? UnknownKeyTtl : KeyTtl));
        }

        return key;
    }

    private VerifiedWebhook? Reject(string reason)
    {
        LogRejected(logger, reason);
        return null;
    }

    [LoggerMessage(EventId = 5501, Level = LogLevel.Warning, Message = "Webhook rejected: {Reason}")]
    private static partial void LogRejected(ILogger logger, string reason);
}
