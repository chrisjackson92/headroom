using System.Net;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Headroom.Infrastructure.Configuration;

/// <summary>Environment-dependent rules for <see cref="CryptoOptions"/> (BLU-003 §10).</summary>
public sealed class CryptoOptionsValidator(IHostEnvironment environment) : IValidateOptions<CryptoOptions>
{
    /// <summary>Required key length in bytes (AES-256).</summary>
    public const int KekBytes = 32;

    /// <inheritdoc />
    public ValidateOptionsResult Validate(string? name, CryptoOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (environment.IsProduction())
        {
            if (string.IsNullOrWhiteSpace(options.KeyVaultKeyId))
            {
                return ValidateOptionsResult.Fail("Crypto:KeyVaultKeyId is required in Production.");
            }

            return string.IsNullOrEmpty(options.LocalDevKek)
                ? ValidateOptionsResult.Success
                : ValidateOptionsResult.Fail("Crypto:LocalDevKek must not be set in Production.");
        }

        if (string.IsNullOrWhiteSpace(options.LocalDevKek) && string.IsNullOrWhiteSpace(options.KeyVaultKeyId))
        {
            return ValidateOptionsResult.Fail(
                "Crypto:LocalDevKek is required outside Production. Locally: dotnet user-secrets set \"Crypto:LocalDevKek\" <base64 32 bytes> --project backend/src/Headroom.Api");
        }

        return options.LocalDevKek is null || IsBase64Key(options.LocalDevKek)
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail("Crypto:LocalDevKek must be base64 encoding exactly 32 bytes.");
    }

    private static bool IsBase64Key(string value)
    {
        var buffer = new byte[KekBytes + 1];
        return Convert.TryFromBase64String(value, buffer, out var written) && written == KekBytes;
    }
}

/// <summary>
/// Rules for <see cref="PlaidOptions"/> (EVO-004 item 3): Sandbox credentials are required; Production credentials are
/// optional (real linking is disabled until SPR-008) but must be complete when present.
/// </summary>
public sealed class PlaidOptionsValidator : IValidateOptions<PlaidOptions>
{
    /// <inheritdoc />
    public ValidateOptionsResult Validate(string? name, PlaidOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (string.IsNullOrWhiteSpace(options.Sandbox.ClientId) || string.IsNullOrWhiteSpace(options.Sandbox.Secret))
        {
            return ValidateOptionsResult.Fail(
                "Plaid:Sandbox:ClientId and Plaid:Sandbox:Secret are required. Locally: dotnet user-secrets set \"Plaid:Sandbox:ClientId\" <value> --project backend/src/Headroom.Api (same for Secret).");
        }

        var production = options.Production;
        return string.IsNullOrWhiteSpace(production.ClientId) != string.IsNullOrWhiteSpace(production.Secret)
            ? ValidateOptionsResult.Fail("Plaid:Production:ClientId and Plaid:Production:Secret must be set together.")
            : ValidateOptionsResult.Success;
    }
}

/// <summary>Conditional rules for <see cref="EmailOptions"/>.</summary>
public sealed class EmailOptionsValidator : IValidateOptions<EmailOptions>
{
    /// <inheritdoc />
    public ValidateOptionsResult Validate(string? name, EmailOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return options.Provider == "acs" && string.IsNullOrWhiteSpace(options.AcsConnectionString)
            ? ValidateOptionsResult.Fail("Email:AcsConnectionString is required when Email:Provider is 'acs'.")
            : ValidateOptionsResult.Success;
    }
}

/// <summary>Rules for <see cref="SecurityOptions"/>: every entry is a CIDR; Production must list the ingress range.</summary>
public sealed class SecurityOptionsValidator(IHostEnvironment environment) : IValidateOptions<SecurityOptions>
{
    /// <inheritdoc />
    public ValidateOptionsResult Validate(string? name, SecurityOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var invalid = options.TrustedProxyNetworks.Where(n => !IPNetwork.TryParse(n, out _)).ToList();
        if (invalid.Count > 0)
        {
            return ValidateOptionsResult.Fail($"Security:TrustedProxyNetworks has invalid CIDR entries: {string.Join(", ", invalid)}.");
        }

        return environment.IsProduction() && options.TrustedProxyNetworks.Count == 0
            ? ValidateOptionsResult.Fail("Security:TrustedProxyNetworks is required in Production.")
            : ValidateOptionsResult.Success;
    }
}
