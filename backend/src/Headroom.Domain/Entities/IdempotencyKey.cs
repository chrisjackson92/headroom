using Headroom.Domain.Common;

namespace Headroom.Domain.Entities;

/// <summary>Stored result for an <c>Idempotency-Key</c> request (BLU-002 §3.18, EVO-002, CON-001 §8).</summary>
public sealed class IdempotencyKey : IUserOwned
{
    /// <inheritdoc />
    public Guid UserId { get; set; }

    /// <summary>Client-supplied key.</summary>
    public Guid Key { get; set; }

    /// <summary>SHA-256 of method + path + body.</summary>
    public required string RequestHash { get; set; }

    /// <summary>Response status; <c>null</c> while the request is in flight.</summary>
    public short? StatusCode { get; set; }

    /// <summary>Stored JSON response body. Never contains secrets.</summary>
    public string? ResponseBody { get; set; }

    /// <summary>UTC instant the key was first seen.</summary>
    public DateTimeOffset CreatedAt { get; set; }
}
