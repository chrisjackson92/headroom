// SECURITY-CRITICAL: requires independent review
// The one writer of audit_events (CON-001 §2.6, BLU-002 §3.17). Rows are added to the unit of work; the caller
// saves, so an event commits together with the change it describes. Passwords, codes and tokens never reach here.
using System.Text.Json;
using Headroom.Application.Abstractions;
using Headroom.Domain.Common;
using Headroom.Domain.Entities;

namespace Headroom.Application.Features.Security;

/// <summary>Records security events with the client's IP and user agent.</summary>
public sealed class AuditLog(IAppDbContext db, IRequestMetadata request, TimeProvider time)
{
    /// <summary>Column limit of <c>attempted_email</c> and <c>user_agent</c> (BLU-002 §3.17).</summary>
    public const int MaxTextLength = 256;

    private static readonly JsonSerializerOptions DetailJson = new() { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };

    /// <summary>Records a successful event.</summary>
    /// <param name="type">Event type.</param>
    /// <param name="userId">Subject, if known.</param>
    /// <param name="attemptedEmail">Submitted identifier, for sign-in attempts.</param>
    /// <param name="detail">Small non-sensitive object; keys are written in snake_case.</param>
    public void Success(AuditEventType type, Guid? userId, string? attemptedEmail = null, object? detail = null) =>
        Add(type, userId, AuditOutcome.Success, null, attemptedEmail, detail);

    /// <summary>Records a failed event.</summary>
    /// <param name="type">Event type.</param>
    /// <param name="userId">Subject, if known.</param>
    /// <param name="reason">Internal reason; never shown to a client.</param>
    /// <param name="attemptedEmail">Submitted identifier, for sign-in attempts.</param>
    public void Failure(AuditEventType type, Guid? userId, AuditFailureReason reason, string? attemptedEmail = null) =>
        Add(type, userId, AuditOutcome.Failure, reason, attemptedEmail, null);

    /// <summary>Records an event that has no success or failure.</summary>
    /// <param name="type">Event type.</param>
    /// <param name="userId">Subject, if known.</param>
    /// <param name="attemptedEmail">Submitted identifier.</param>
    /// <param name="detail">Small non-sensitive object.</param>
    public void Note(AuditEventType type, Guid? userId, string? attemptedEmail = null, object? detail = null) =>
        Add(type, userId, null, null, attemptedEmail, detail);

    /// <summary>Normalizes a submitted email for storage: trimmed, lowercase, no control characters, bounded.</summary>
    /// <param name="email">Submitted value.</param>
    /// <returns>The stored form, or <c>null</c> when empty.</returns>
    public static string? NormalizeAttemptedEmail(string? email) => Clean(email?.Trim().ToLowerInvariant());

    private static string? Clean(string? value)
    {
        if (value is null)
        {
            return null;
        }

        var cleaned = string.Concat(value.Where(c => !char.IsControl(c)).Take(MaxTextLength));
        return cleaned.Length == 0 ? null : cleaned;
    }

    private void Add(
        AuditEventType type,
        Guid? userId,
        AuditOutcome? outcome,
        AuditFailureReason? reason,
        string? attemptedEmail,
        object? detail) =>
        db.AuditEvents.Add(new AuditEvent
        {
            UserId = userId,
            EventType = type,
            Outcome = outcome,
            FailureReason = reason,
            AttemptedEmail = NormalizeAttemptedEmail(attemptedEmail),
            IpAddress = request.ClientIp,
            UserAgent = Clean(request.UserAgent),
            Detail = detail is null ? null : JsonSerializer.Serialize(detail, DetailJson),
            CreatedAt = time.GetUtcNow(),
        });
}
