using Azure.Identity;
using Azure.Security.KeyVault.Keys.Cryptography;
using Headroom.Application.Abstractions;
using Headroom.Infrastructure.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Headroom.Infrastructure.Security;

/// <summary>Registration of envelope encryption.</summary>
public static class CryptoSetup
{
    /// <summary>
    /// Registers <see cref="IEnvelopeEncryptor"/> and <see cref="IKeyWrapper"/>: Key Vault when
    /// <c>Crypto:KeyVaultKeyId</c> is set (Managed Identity), otherwise the local user-secrets key.
    /// Requires <see cref="CryptoOptions"/> to be registered.
    /// </summary>
    /// <param name="services">Service collection.</param>
    /// <returns>The same collection.</returns>
    public static IServiceCollection AddEnvelopeEncryption(this IServiceCollection services)
    {
        services.AddSingleton<IKeyWrapper>(sp =>
        {
            var options = sp.GetRequiredService<IOptions<CryptoOptions>>();
            if (string.IsNullOrWhiteSpace(options.Value.KeyVaultKeyId))
            {
                return new LocalDevKeyWrapper(options);
            }

            var credential = new DefaultAzureCredential();
            return new KeyVaultKeyWrapper(new Uri(options.Value.KeyVaultKeyId), uri => new CryptographyClient(uri, credential));
        });
        services.AddSingleton<IEnvelopeEncryptor, EnvelopeEncryptor>();
        return services;
    }
}
