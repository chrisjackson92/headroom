using Headroom.Domain.Common;

namespace Headroom.Domain.Entities;

/// <summary>
/// One linked login at one institution through one provider, e.g. a Plaid Item (BLU-002 §3.4).
/// The credential is stored only as envelope-encrypted bytes (GOV-008 §9) and is never returned or logged.
/// </summary>
public sealed class Connection : IUserOwned, IHasTimestamps
{
    /// <summary>UUID v7 primary key.</summary>
    public Guid Id { get; set; }

    /// <inheritdoc />
    public Guid UserId { get; set; }

    /// <summary>Aggregation provider.</summary>
    public ProviderCode Provider { get; set; }

    /// <summary>Provider environment.</summary>
    public ProviderEnvironment Environment { get; set; }

    /// <summary>Provider item ID (Plaid <c>item_id</c>), if any.</summary>
    public string? ExternalItemId { get; set; }

    /// <summary>Provider institution ID.</summary>
    public string? InstitutionId { get; set; }

    /// <summary>Institution display name.</summary>
    public required string InstitutionName { get; set; }

    /// <summary>AES-256-GCM ciphertext (nonce + tag included) of the provider credential.</summary>
    public required byte[] EncryptedCredential { get; set; }

    /// <summary>Data key wrapped by the key-encryption key.</summary>
    public required byte[] WrappedDataKey { get; set; }

    /// <summary>Key-encryption key version, for rotation.</summary>
    public required string KeyVersion { get; set; }

    /// <summary>Lifecycle state.</summary>
    public ConnectionStatus Status { get; set; } = ConnectionStatus.Active;

    /// <summary>Sanitized provider error code. Never a token.</summary>
    public string? StatusDetail { get; set; }

    /// <summary>Provider sync cursor.</summary>
    public string? SyncCursor { get; set; }

    /// <summary>Last successful sync.</summary>
    public DateTimeOffset? LastSyncedAt { get; set; }

    /// <summary>When the provider consent or refresh token expires.</summary>
    public DateTimeOffset? ConsentExpiresAt { get; set; }

    /// <inheritdoc />
    public DateTimeOffset CreatedAt { get; set; }

    /// <inheritdoc />
    public DateTimeOffset UpdatedAt { get; set; }
}
