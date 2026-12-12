// Strongly typed options for every BLU-003 §10 configuration key. Each class is bound and validated on
// start (ValidateDataAnnotations().ValidateOnStart()); see OptionsRegistration. Secrets arrive through
// dotnet user-secrets (dev) or Key Vault (prod) and never through appsettings*.json (GOV-008 §9).
using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Configuration;

namespace Headroom.Infrastructure.Configuration;

/// <summary><c>ConnectionStrings:Headroom</c> (BLU-003 §10, required).</summary>
public sealed class DatabaseOptions
{
    /// <summary>Configuration section.</summary>
    public const string Section = "ConnectionStrings";

    /// <summary>PostgreSQL connection string.</summary>
    [Required(ErrorMessage = "ConnectionStrings:Headroom is required. Locally: dotnet user-secrets set \"ConnectionStrings:Headroom\" \"Host=localhost;Port=5432;Database=headroom;Username=headroom;Password=<from .env>\" --project backend/src/Headroom.Api")]
    public string Headroom { get; set; } = string.Empty;
}

/// <summary><c>Plaid:*</c> (BLU-003 §10). Credentials are secrets.</summary>
public sealed class PlaidOptions
{
    /// <summary>Configuration section.</summary>
    public const string Section = "Plaid";

    /// <summary>
    /// Sandbox credentials. Required from SPR-003 (EVO-004 item 3, BLU-003 §10); <see cref="PlaidOptionsValidator"/> enforces it.
    /// Locally: <c>dotnet user-secrets set "Plaid:Sandbox:ClientId" ... --project backend/src/Headroom.Api</c> (same for <c>Secret</c>).
    /// </summary>
    public PlaidCredentials Sandbox { get; set; } = new();

    /// <summary>Production credentials; only when real linking is enabled.</summary>
    public PlaidCredentials Production { get; set; } = new();

    /// <summary>Public webhook URL, e.g. <c>https://host/api/webhooks/plaid</c>.</summary>
    [Required(ErrorMessage = "Plaid:WebhookUrl is required.")]
    [Url(ErrorMessage = "Plaid:WebhookUrl must be an absolute URL.")]
    public string WebhookUrl { get; set; } = string.Empty;
}

/// <summary>A Plaid client ID and secret pair.</summary>
public sealed class PlaidCredentials
{
    /// <summary>Plaid client ID.</summary>
    public string? ClientId { get; set; }

    /// <summary>Plaid secret. Never logged.</summary>
    public string? Secret { get; set; }
}

/// <summary><c>Crypto:*</c> envelope-encryption key settings (BLU-003 §10, GOV-008 §9).</summary>
public sealed class CryptoOptions
{
    /// <summary>Configuration section.</summary>
    public const string Section = "Crypto";

    /// <summary>Key Vault key URI (production; Managed Identity auth).</summary>
    [Url(ErrorMessage = "Crypto:KeyVaultKeyId must be an absolute URL.")]
    public string? KeyVaultKeyId { get; set; }

    /// <summary>Base64 256-bit local key-encryption key (development only, user-secrets).</summary>
    public string? LocalDevKek { get; set; }
}

/// <summary><c>Email:*</c> (BLU-003 §10).</summary>
public sealed class EmailOptions
{
    /// <summary>Configuration section.</summary>
    public const string Section = "Email";

    /// <summary><c>acs</c> or <c>smtp</c>.</summary>
    [Required(ErrorMessage = "Email:Provider is required (acs or smtp).")]
    [RegularExpression("^(acs|smtp)$", ErrorMessage = "Email:Provider must be 'acs' or 'smtp'.")]
    public string Provider { get; set; } = string.Empty;

    /// <summary>Azure Communication Services connection string (production secret).</summary>
    public string? AcsConnectionString { get; set; }

    /// <summary>SMTP host when <see cref="Provider"/> is <c>smtp</c>; Mailpit locally.</summary>
    [Required]
    public string SmtpHost { get; set; } = "localhost";

    /// <summary>SMTP port.</summary>
    [Range(1, 65535)]
    public int SmtpPort { get; set; } = 1025;

    /// <summary>Sender address.</summary>
    [Required(ErrorMessage = "Email:From is required.")]
    [EmailAddress(ErrorMessage = "Email:From must be an email address.")]
    public string From { get; set; } = string.Empty;
}

/// <summary><c>Security:*</c> (BLU-003 §10).</summary>
public sealed class SecurityOptions
{
    /// <summary>Configuration section.</summary>
    public const string Section = "Security";

    /// <summary>
    /// CIDR ranges whose <c>X-Forwarded-For</c> is trusted (the Container Apps ingress). Nothing else is trusted,
    /// not even loopback (CON-001 §2.6, BLU-002 §3.17).
    /// </summary>
    public IList<string> TrustedProxyNetworks { get; set; } = [];
}

/// <summary><c>App:*</c> (BLU-003 §10).</summary>
public sealed class AppOptions
{
    /// <summary>Configuration section.</summary>
    public const string Section = "App";

    /// <summary>Public origin used in emails, e.g. <c>https://host</c>.</summary>
    [Required(ErrorMessage = "App:PublicBaseUrl is required.")]
    [Url(ErrorMessage = "App:PublicBaseUrl must be an absolute URL.")]
    public string PublicBaseUrl { get; set; } = string.Empty;
}

/// <summary>Root-level telemetry keys (BLU-003 §10).</summary>
public sealed class TelemetryOptions
{
    /// <summary>Azure Monitor connection string. The exporter is enabled only when set.</summary>
    [ConfigurationKeyName("APPLICATIONINSIGHTS_CONNECTION_STRING")]
    public string? ApplicationInsightsConnectionString { get; set; }
}
