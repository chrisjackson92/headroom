// SECURITY-CRITICAL: requires independent review
// Production key-encryption key in Azure Key Vault (GOV-008 §9). The RSA key never leaves the vault: data keys
// are wrapped and unwrapped by the vault (RSA-OAEP-256). Authentication is the app's Managed Identity
// (DefaultAzureCredential); there is no client secret. key_version is the vault key version, so a rotated key
// can still unwrap older records (BLU-002 §3.4).
using System.Security.Cryptography;
using Azure.Security.KeyVault.Keys.Cryptography;
using Headroom.Application.Abstractions;

namespace Headroom.Infrastructure.Security;

/// <summary><see cref="IKeyWrapper"/> backed by an Azure Key Vault RSA key.</summary>
/// <param name="keyId">Key URI without a version: <c>https://vault.vault.azure.net/keys/name</c>.</param>
/// <param name="clients">Creates a crypto client for a key URI (with or without version); replaced in tests.</param>
public sealed class KeyVaultKeyWrapper(Uri keyId, Func<Uri, CryptographyClient> clients) : IKeyWrapper
{
    private static readonly KeyWrapAlgorithm Algorithm = KeyWrapAlgorithm.RsaOaep256;

    /// <inheritdoc />
    public async Task<WrappedKey> WrapAsync(ReadOnlyMemory<byte> dataKey, CancellationToken cancellationToken)
    {
        var result = await clients(keyId).WrapKeyAsync(Algorithm, dataKey.ToArray(), cancellationToken);
        return new WrappedKey(result.EncryptedKey, VersionOf(result.KeyId));
    }

    /// <inheritdoc />
    public async Task<byte[]> UnwrapAsync(ReadOnlyMemory<byte> wrappedKey, string keyVersion, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(keyVersion) || keyVersion.Contains('/', StringComparison.Ordinal))
        {
            throw new CryptographicException("Unknown key version.");
        }

        var versioned = new Uri($"{keyId.AbsoluteUri.TrimEnd('/')}/{keyVersion}");
        var result = await clients(versioned).UnwrapKeyAsync(Algorithm, wrappedKey.ToArray(), cancellationToken);
        return result.Key;
    }

    private static string VersionOf(string keyUri)
    {
        var trimmed = keyUri.TrimEnd('/');
        return trimmed[(trimmed.LastIndexOf('/') + 1)..];
    }
}
