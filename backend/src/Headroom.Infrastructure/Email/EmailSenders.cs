// The two IEmailSender implementations (BLU-003 §10): SMTP to Mailpit in development, Azure Communication
// Services in production, selected by Email:Provider.
using Azure;
using Azure.Communication.Email;
using Headroom.Application.Abstractions;
using Headroom.Infrastructure.Configuration;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using AcsMessage = Azure.Communication.Email.EmailMessage;
using EmailMessage = Headroom.Application.Abstractions.EmailMessage;

namespace Headroom.Infrastructure.Email;

/// <summary>Sends through an SMTP server with MailKit.</summary>
public sealed class SmtpEmailSender(IOptions<EmailOptions> options) : IEmailSender
{
    /// <inheritdoc />
    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(message);
        var settings = options.Value;
        using var mime = new MimeMessage();
        mime.From.Add(MailboxAddress.Parse(settings.From));
        mime.To.Add(MailboxAddress.Parse(message.To));
        mime.Subject = message.Subject;
        mime.Body = new BodyBuilder { TextBody = message.TextBody, HtmlBody = message.HtmlBody }.ToMessageBody();

        using var client = new SmtpClient();
        await client.ConnectAsync(settings.SmtpHost, settings.SmtpPort, SecureSocketOptions.StartTlsWhenAvailable, cancellationToken);
        await client.SendAsync(mime, cancellationToken);
        await client.DisconnectAsync(quit: true, cancellationToken);
    }
}

/// <summary>Sends through Azure Communication Services Email.</summary>
public sealed class AcsEmailSender(EmailClient client, IOptions<EmailOptions> options) : IEmailSender
{
    /// <inheritdoc />
    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(message);
        var content = new EmailContent(message.Subject) { PlainText = message.TextBody, Html = message.HtmlBody };
        var email = new AcsMessage(options.Value.From, message.To, content);

        // Started, not Completed: acceptance by the service is enough; delivery is asynchronous.
        await client.SendAsync(WaitUntil.Started, email, cancellationToken);
    }
}
