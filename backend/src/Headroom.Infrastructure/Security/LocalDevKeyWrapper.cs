// SECURITY-CRITICAL: requires independent review
// Key-encryption key for local development and tests only: a 256-bit key from user-secrets (Crypto:LocalDevKek).
// Production uses KeyVaultKeyWrapper; CryptoOptionsValidator refuses a local KEK in Production (BLU-003 §10).
// Wrapped layout: nonce (12) || wrapped key (32) || tag (16), AES-256-GCM.
using System.Security.Cryptography;
using Headroom.Application.Abstractions;
using Headroom.Infrastructure.Configuration;
using Microsoft.Extensions.Options;

namespace Headroom.Infrastructure.Security;

/// <summary><see cref="IKeyWrapper"/> backed by a locally configured key.</summary>
public sealed class LocalDevKeyWrapper : IKeyWrapper
{
    /// <summary>The only key version this wrapper knows.</summary>
    public const string Version = "local-v1";

    private static readonly byte[] WrapContext = "headroom.local-kek.v1"u8.ToArray();
    private readonly byte[] _kek;

    /// <summary>Reads the key from options.</summary>
    /// <param name="options">Crypto options; <see cref="CryptoOptions.LocalDevKek"/> must be base64 of 32 bytes.</param>
    public LocalDevKeyWrapper(IOptions<CryptoOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var base64 = options.Value.LocalDevKek;
        _kek = string.IsNullOrWhiteSpace(base64)
            ? throw new InvalidOperationException("Crypto:LocalDevKek is required for the local key wrapper.")
            : Convert.FromBase64String(base64);
        if (_kek.Length != CryptoOptionsValidator.KekBytes)
        {
            throw new InvalidOperationException("Crypto:LocalDevKek must be 32 bytes.");
        }
    }

    /// <inheritdoc />
    public Task<WrappedKey> WrapAsync(ReadOnlyMemory<byte> dataKey, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var output = new byte[EnvelopeEncryptor.NonceBytes + dataKey.Length + EnvelopeEncryptor.TagBytes];
        var nonce = output.AsSpan(0, EnvelopeEncryptor.NonceBytes);
        RandomNumberGenerator.Fill(nonce);
        using var aes = new AesGcm(_kek, EnvelopeEncryptor.TagBytes);
        aes.Encrypt(
            nonce,
            dataKey.Span,
            output.AsSpan(EnvelopeEncryptor.NonceBytes, dataKey.Length),
            output.AsSpan(EnvelopeEncryptor.NonceBytes + dataKey.Length, EnvelopeEncryptor.TagBytes),
            WrapContext);
        return Task.FromResult(new WrappedKey(output, Version));
    }

    /// <inheritdoc />
    public Task<byte[]> UnwrapAsync(ReadOnlyMemory<byte> wrappedKey, string keyVersion, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (keyVersion != Version)
        {
            throw new CryptographicException("Unknown key version.");
        }

        var wrapped = wrappedKey.Span;
        if (wrapped.Length <= EnvelopeEncryptor.NonceBytes + EnvelopeEncryptor.TagBytes)
        {
            throw new CryptographicException("The wrapped key is truncated.");
        }

        var key = new byte[wrapped.Length - EnvelopeEncryptor.NonceBytes - EnvelopeEncryptor.TagBytes];
        using var aes = new AesGcm(_kek, EnvelopeEncryptor.TagBytes);
        aes.Decrypt(
            wrapped[..EnvelopeEncryptor.NonceBytes],
            wrapped[EnvelopeEncryptor.NonceBytes..^EnvelopeEncryptor.TagBytes],
            wrapped[^EnvelopeEncryptor.TagBytes..],
            key,
            WrapContext);
        return Task.FromResult(key);
    }
}
