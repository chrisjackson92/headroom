using System.Net;
using Headroom.Domain.Common;

namespace Headroom.Domain.Entities;

/// <summary>
/// A security audit record (BLU-002 §3.17). Passwords and TOTP codes are never recorded.
/// <see cref="UserId"/> is <c>null</c> for attempts against unknown emails and after account deletion.
/// </summary>
public sealed class AuditEvent
{
    /// <summary>UUID v7 primary key.</summary>
    public Guid Id { get; set; }

    /// <summary>Subject user, if known.</summary>
    public Guid? UserId { get; set; }

    /// <summary>Event type.</summary>
    public AuditEventType EventType { get; set; }

    /// <summary>Required for login and MFA events.</summary>
    public AuditOutcome? Outcome { get; set; }

    /// <summary>Internal-only failure reason.</summary>
    public AuditFailureReason? FailureReason { get; set; }

    /// <summary>Normalized lowercase identifier submitted on login, at most 256 characters.</summary>
    public string? AttemptedEmail { get; set; }

    /// <summary>Client IP from the trusted forwarded header.</summary>
    public IPAddress? IpAddress { get; set; }

    /// <summary>User agent, truncated to 256 characters.</summary>
    public string? UserAgent { get; set; }

    /// <summary>JSON detail. No secrets or financial values.</summary>
    public string? Detail { get; set; }

    /// <summary>UTC instant the event was recorded.</summary>
    public DateTimeOffset CreatedAt { get; set; }
}
