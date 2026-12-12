// SECURITY-CRITICAL: requires independent review
// Ports for envelope encryption of provider credentials (BLU-003 §5, GOV-008 §9). Reading guide:
//   IEnvelopeEncryptor encrypts one secret with a fresh data key; IKeyWrapper protects that data key with a
//   key-encryption key (Key Vault in production, a user-secrets key locally). Plaintext secrets exist only in
//   memory for the duration of a call and are never logged or returned by the API.
namespace Headroom.Application.Abstractions;

/// <summary>A data key protected by a key-encryption key.</summary>
/// <param name="Bytes">The wrapped data key.</param>
/// <param name="KeyVersion">Version of the key-encryption key that wrapped it, stored for rotation.</param>
public sealed record WrappedKey(byte[] Bytes, string KeyVersion);

/// <summary>Wraps and unwraps data keys with the key-encryption key (BLU-003 §1.1 <c>IKeyWrapper</c>).</summary>
public interface IKeyWrapper
{
    /// <summary>Wraps a data key with the current key-encryption key version.</summary>
    /// <param name="dataKey">The 32-byte plaintext data key. The caller owns and clears it.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The wrapped key and the key version used.</returns>
    Task<WrappedKey> WrapAsync(ReadOnlyMemory<byte> dataKey, CancellationToken cancellationToken);

    /// <summary>Unwraps a data key with the key version recorded when it was wrapped.</summary>
    /// <param name="wrappedKey">Bytes returned by <see cref="WrapAsync"/>.</param>
    /// <param name="keyVersion">Version returned by <see cref="WrapAsync"/>.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The plaintext data key. The caller must clear it.</returns>
    /// <exception cref="System.Security.Cryptography.CryptographicException">The key or version is unknown, or the wrapped key was altered.</exception>
    Task<byte[]> UnwrapAsync(ReadOnlyMemory<byte> wrappedKey, string keyVersion, CancellationToken cancellationToken);
}

/// <summary>One envelope-encrypted secret, exactly as stored in <c>connections</c> (BLU-002 §3.4).</summary>
/// <param name="Ciphertext">AES-256-GCM output: 12-byte nonce, ciphertext, 16-byte tag.</param>
/// <param name="WrappedDataKey">The data key wrapped by the key-encryption key.</param>
/// <param name="KeyVersion">Key-encryption key version that wrapped the data key.</param>
public sealed record EncryptedSecret(byte[] Ciphertext, byte[] WrappedDataKey, string KeyVersion)
{
    /// <summary>Redacted so the bytes cannot reach a log through string formatting.</summary>
    /// <returns>A fixed placeholder.</returns>
    public override string ToString() => $"EncryptedSecret [redacted, key {KeyVersion}]";
}

/// <summary>Encrypts and decrypts one secret per record (AES-256-GCM, random data key per record).</summary>
public interface IEnvelopeEncryptor
{
    /// <summary>Encrypts <paramref name="plaintext"/> with a fresh data key.</summary>
    /// <param name="plaintext">The secret.</param>
    /// <param name="associatedData">Context bound into the tag (for example the owning row's ID); must be supplied again to decrypt.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The encrypted secret.</returns>
    Task<EncryptedSecret> EncryptAsync(string plaintext, ReadOnlyMemory<byte> associatedData, CancellationToken cancellationToken);

    /// <summary>Decrypts a secret. Any alteration of nonce, ciphertext, tag, wrapped key or context fails.</summary>
    /// <param name="secret">The stored secret.</param>
    /// <param name="associatedData">The context supplied to <see cref="EncryptAsync"/>.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The plaintext. Keep it in memory only.</returns>
    /// <exception cref="System.Security.Cryptography.CryptographicException">The secret failed authentication.</exception>
    Task<string> DecryptAsync(EncryptedSecret secret, ReadOnlyMemory<byte> associatedData, CancellationToken cancellationToken);
}
