using System.Net;

namespace Headroom.Application.Abstractions;

/// <summary>An email ready to send.</summary>
/// <param name="To">Recipient address.</param>
/// <param name="Subject">Subject.</param>
/// <param name="TextBody">Plain-text body.</param>
/// <param name="HtmlBody">HTML body.</param>
public sealed record EmailMessage(string To, string Subject, string TextBody, string HtmlBody);

/// <summary>Delivers one email (BLU-003 §1.1). Implementations: SMTP (dev) and Azure Communication Services.</summary>
public interface IEmailSender
{
    /// <summary>Sends the message.</summary>
    /// <param name="message">Message.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task.</returns>
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken);
}

/// <summary>What the owner is told when a lockout starts (CON-001 §2.4).</summary>
/// <param name="Email">Account email.</param>
/// <param name="TimeZone">The user's IANA time zone.</param>
/// <param name="OccurredAt">When the lockout started.</param>
/// <param name="ClientIp">Client IP.</param>
/// <param name="UserAgent">Raw user agent; only an approximation is put in the email.</param>
public sealed record LockoutNotice(string Email, string TimeZone, DateTimeOffset OccurredAt, IPAddress? ClientIp, string? UserAgent);

/// <summary>
/// Composes and queues account emails. Queuing returns immediately, so response time does not reveal whether an
/// email was sent.
/// </summary>
public interface IAccountMailer
{
    /// <summary>Queues the email-confirmation link.</summary>
    /// <param name="email">Recipient.</param>
    /// <param name="userId">User.</param>
    /// <param name="token">URL-safe token.</param>
    void QueueEmailConfirmation(string email, Guid userId, string token);

    /// <summary>Queues the "you already have an account" notice.</summary>
    /// <param name="email">Recipient.</param>
    void QueueAlreadyRegistered(string email);

    /// <summary>Queues the password reset link.</summary>
    /// <param name="email">Recipient.</param>
    /// <param name="token">URL-safe token.</param>
    void QueuePasswordReset(string email, string token);

    /// <summary>Queues the lockout notice.</summary>
    /// <param name="notice">Facts of the lockout.</param>
    void QueueLockoutNotice(LockoutNotice notice);
}

/// <summary>Checks a password against known breaches (CON-001 §2.5).</summary>
public interface IPwnedPasswordChecker
{
    /// <summary>Whether the password appears in a breach corpus. Fails open: <c>false</c> if the service is unreachable.</summary>
    /// <param name="password">Candidate.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns><c>true</c> when breached.</returns>
    Task<bool> IsBreachedAsync(string password, CancellationToken cancellationToken);
}
