using Headroom.Domain.Common;

namespace Headroom.Domain.Entities;

/// <summary>An inbound provider webhook, deduplicated by (provider, dedupe key) (BLU-002 §3.18).</summary>
public sealed class WebhookEvent
{
    /// <summary>UUID v7 primary key.</summary>
    public Guid Id { get; set; }

    /// <summary>Sending provider.</summary>
    public required string Provider { get; set; }

    /// <summary>Provider-specific idempotency key.</summary>
    public required string DedupeKey { get; set; }

    /// <summary>When the webhook arrived.</summary>
    public DateTimeOffset ReceivedAt { get; set; }

    /// <summary>When processing finished.</summary>
    public DateTimeOffset? ProcessedAt { get; set; }

    /// <summary>Processing state.</summary>
    public WebhookEventStatus Status { get; set; }

    /// <summary>JSON payload. Must contain no tokens.</summary>
    public required string Payload { get; set; }
}
