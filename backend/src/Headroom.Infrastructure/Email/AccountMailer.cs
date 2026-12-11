// SECURITY-CRITICAL: requires independent review
// Account email templates (CON-001 §2.4, §2.5). No user-supplied text goes into a message: no display name, and the
// user agent is reduced to a browser/OS guess from a fixed list, so nobody can use our mail to deliver their words
// or links. Links are built only from App:PublicBaseUrl. Paths match the SPA routes (BLU-004 §6.1).
using System.Globalization;
using System.Net;
using Headroom.Application.Abstractions;
using Headroom.Infrastructure.Configuration;
using Microsoft.Extensions.Options;

namespace Headroom.Infrastructure.Email;

/// <summary>Builds account emails (text and HTML) and queues them.</summary>
public sealed class AccountMailer(IEmailOutbox outbox, IOptions<AppOptions> app) : IAccountMailer
{
    private static readonly (string Token, string Name)[] Browsers =
        [("Edg", "Edge"), ("OPR", "Opera"), ("Firefox", "Firefox"), ("Chrome", "Chrome"), ("Safari", "Safari")];

    private static readonly (string Token, string Name)[] Systems =
        [("Windows", "Windows"), ("Android", "Android"), ("iPhone", "iOS"), ("iPad", "iPadOS"), ("Mac OS", "macOS"), ("Linux", "Linux")];

    /// <inheritdoc />
    public void QueueEmailConfirmation(string email, Guid userId, string token) => Queue(
        email,
        "Confirm your Headroom email address",
        ["Confirm your email address to finish creating your Headroom account."],
        ("Confirm email", Link($"confirm-email?userId={userId}&token={token}")),
        "If you did not create an account, ignore this message.");

    /// <inheritdoc />
    public void QueueAlreadyRegistered(string email) => Queue(
        email,
        "You already have a Headroom account",
        ["Someone tried to register with this email address. You already have an account, so nothing changed."],
        ("Reset your password", Link("forgot-password")),
        "If this was not you, no action is needed.");

    /// <inheritdoc />
    public void QueuePasswordReset(string email, string token) => Queue(
        email,
        "Reset your Headroom password",
        ["Use the link below to choose a new password. It works once and expires in one hour."],
        ("Reset password", Link($"reset-password?email={Uri.EscapeDataString(email)}&token={token}")),
        "If you did not ask for this, ignore this message. Your password is unchanged.");

    /// <inheritdoc />
    public void QueueLockoutNotice(LockoutNotice notice)
    {
        ArgumentNullException.ThrowIfNull(notice);
        var zone = TimeZoneInfo.TryFindSystemTimeZoneById(notice.TimeZone, out var found) ? found : TimeZoneInfo.Utc;
        var local = TimeZoneInfo.ConvertTime(notice.OccurredAt, zone);
        Queue(
            notice.Email,
            "Your Headroom account was temporarily locked",
            [
                "We locked sign-in for a short time after several failed attempts.",
                string.Create(CultureInfo.InvariantCulture, $"Time: {local:yyyy-MM-dd HH:mm} ({zone.Id})"),
                $"IP address: {notice.ClientIp?.ToString() ?? "unknown"}",
                $"Device: {Describe(notice.UserAgent)}",
            ],
            ("Wasn't you? Reset your password", Link("forgot-password")),
            "If this was you, wait a while and try again.");
    }

    private static string Describe(string? userAgent)
    {
        var browser = Browsers.FirstOrDefault(b => userAgent?.Contains(b.Token, StringComparison.Ordinal) == true).Name;
        var system = Systems.FirstOrDefault(s => userAgent?.Contains(s.Token, StringComparison.Ordinal) == true).Name;
        return $"{browser ?? "Unknown browser"} on {system ?? "unknown system"}";
    }

    private string Link(string pathAndQuery) => $"{app.Value.PublicBaseUrl.TrimEnd('/')}/{pathAndQuery}";

    private void Queue(string to, string subject, IReadOnlyList<string> lines, (string Label, string Url) link, string footer)
    {
        var text = $"{string.Join('\n', lines)}\n\n{link.Label}:\n{link.Url}\n\n{footer}\n";
        var paragraphs = string.Concat(lines.Select(l => $"<p>{WebUtility.HtmlEncode(l)}</p>"));
        var html = $"<!doctype html><html lang=\"en\"><body>{paragraphs}"
            + $"<p><a href=\"{WebUtility.HtmlEncode(link.Url)}\">{WebUtility.HtmlEncode(link.Label)}</a></p>"
            + $"<p>{WebUtility.HtmlEncode(footer)}</p></body></html>";
        outbox.Enqueue(new EmailMessage(to, subject, text, html));
    }
}
