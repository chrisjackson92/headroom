// SECURITY-CRITICAL: requires independent review
// AES-256-GCM envelope encryption (BLU-003 §5, GOV-008 §9). Reading guide:
//   EncryptAsync → random 32-byte data key → AES-GCM with a random 12-byte nonce → wrap the data key.
//   DecryptAsync → unwrap with the stored key version → AES-GCM verify and decrypt.
// Decision: stored layout is nonce || ciphertext || tag so one BYTEA column holds everything (BLU-002 §3.4).
// Failure modes: a changed byte anywhere, a wrong context, or an unknown key version throws
// CryptographicException; callers must treat that as an integrity incident, never retry with guesses.
// Plaintext and data keys are never logged; data keys are zeroed as soon as they are used.
using System.Security.Cryptography;
using System.Text;
using Headroom.Application.Abstractions;
using Microsoft.Extensions.Logging;

namespace Headroom.Infrastructure.Security;

/// <summary>Envelope encryptor over an <see cref="IKeyWrapper"/>.</summary>
public sealed partial class EnvelopeEncryptor(IKeyWrapper wrapper, ILogger<EnvelopeEncryptor> logger) : IEnvelopeEncryptor
{
    /// <summary>AES-256 key length in bytes.</summary>
    public const int DataKeyBytes = 32;

    /// <summary>GCM nonce length in bytes (NIST SP 800-38D recommends 96 bits).</summary>
    public const int NonceBytes = 12;

    /// <summary>GCM tag length in bytes.</summary>
    public const int TagBytes = 16;

    /// <inheritdoc />
    public async Task<EncryptedSecret> EncryptAsync(string plaintext, ReadOnlyMemory<byte> associatedData, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(plaintext);
        var dataKey = RandomNumberGenerator.GetBytes(DataKeyBytes);
        try
        {
            var output = Seal(dataKey, plaintext, associatedData.Span);
            var wrapped = await wrapper.WrapAsync(dataKey, cancellationToken);
            LogEncrypted(logger, output.Length, wrapped.KeyVersion);
            return new EncryptedSecret(output, wrapped.Bytes, wrapped.KeyVersion);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(dataKey);
        }
    }

    /// <inheritdoc />
    public async Task<string> DecryptAsync(EncryptedSecret secret, ReadOnlyMemory<byte> associatedData, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(secret);
        if (secret.Ciphertext.Length < NonceBytes + TagBytes)
        {
            LogDecryptFailed(logger, secret.KeyVersion);
            throw new CryptographicException("The encrypted secret is empty or truncated.");
        }

        byte[]? dataKey = null;
        try
        {
            dataKey = await wrapper.UnwrapAsync(secret.WrappedDataKey, secret.KeyVersion, cancellationToken);
            return Open(dataKey, secret.Ciphertext, associatedData.Span);
        }
        catch (CryptographicException)
        {
            // Decision: log the key version only, then rethrow. The exception text carries no secret material.
            LogDecryptFailed(logger, secret.KeyVersion);
            throw;
        }
        finally
        {
            if (dataKey is not null)
            {
                CryptographicOperations.ZeroMemory(dataKey);
            }
        }
    }

    private static byte[] Seal(byte[] dataKey, string plaintext, ReadOnlySpan<byte> associatedData)
    {
        var input = Encoding.UTF8.GetBytes(plaintext);
        try
        {
            var output = new byte[NonceBytes + input.Length + TagBytes];
            var nonce = output.AsSpan(0, NonceBytes);
            RandomNumberGenerator.Fill(nonce);
            using var aes = new AesGcm(dataKey, TagBytes);
            aes.Encrypt(nonce, input, output.AsSpan(NonceBytes, input.Length), output.AsSpan(NonceBytes + input.Length, TagBytes), associatedData);
            return output;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(input);
        }
    }

    private static string Open(byte[] dataKey, byte[] stored, ReadOnlySpan<byte> associatedData)
    {
        var cipher = stored.AsSpan();
        var plain = new byte[cipher.Length - NonceBytes - TagBytes];
        try
        {
            using var aes = new AesGcm(dataKey, TagBytes);
            aes.Decrypt(cipher[..NonceBytes], cipher[NonceBytes..^TagBytes], cipher[^TagBytes..], plain, associatedData);
            return Encoding.UTF8.GetString(plain);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plain);
        }
    }

    [LoggerMessage(EventId = 4001, Level = LogLevel.Debug, Message = "Envelope-encrypted a secret ({CipherBytes} bytes) with key version {KeyVersion}")]
    private static partial void LogEncrypted(ILogger logger, int cipherBytes, string keyVersion);

    [LoggerMessage(EventId = 4002, Level = LogLevel.Error, Message = "Envelope decryption failed for key version {KeyVersion}")]
    private static partial void LogDecryptFailed(ILogger logger, string keyVersion);
}
