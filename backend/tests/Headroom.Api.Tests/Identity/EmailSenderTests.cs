// The two email senders and the background outbox (SPR-002-BE T-020, BLU-003 §10). SMTP is exercised against a
// real Mailpit; Azure Communication Services against a stubbed transport (no network, no real account).
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Azure.Communication.Email;
using Azure.Core.Pipeline;
using DotNet.Testcontainers.Builders;
using Headroom.Application.Abstractions;
using Headroom.Infrastructure.Configuration;
using Headroom.Infrastructure.Email;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using EmailMessage = Headroom.Application.Abstractions.EmailMessage;

namespace Headroom.Api.Tests.Identity;

/// <summary>Delivery.</summary>
public sealed class EmailSenderTests
{
    private static readonly EmailMessage Message =
        new("someone@example.test", "Subject line", "Plain body", "<p>Html body</p>");

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    /// <summary>A message sent over SMTP arrives in Mailpit with both bodies.</summary>
    [Fact]
    public async Task SmtpSenderDeliversToMailpit()
    {
        await using var mailpit = new ContainerBuilder("axllent/mailpit:v1.27")
            .WithPortBinding(1025, assignRandomHostPort: true)
            .WithPortBinding(8025, assignRandomHostPort: true)
            .WithWaitStrategy(Wait.ForUnixContainer().UntilHttpRequestIsSucceeded(r => r.ForPort(8025).ForPath("/api/v1/info")))
            .Build();
        await mailpit.StartAsync(Token);
        var options = Options.Create(new EmailOptions
        {
            Provider = "smtp",
            From = "no-reply@headroom.test",
            SmtpHost = mailpit.Hostname,
            SmtpPort = mailpit.GetMappedPublicPort(1025),
        });

        await new SmtpEmailSender(options).SendAsync(Message, Token);

        using var http = new HttpClient { BaseAddress = new Uri($"http://{mailpit.Hostname}:{mailpit.GetMappedPublicPort(8025)}") };
        var list = await http.GetFromJsonAsync<JsonElement>("/api/v1/messages", Token);
        var summary = list.GetProperty("messages").EnumerateArray().ShouldHaveSingleItem();
        summary.GetProperty("Subject").GetString().ShouldBe(Message.Subject);
        summary.GetProperty("To")[0].GetProperty("Address").GetString().ShouldBe(Message.To);
        var full = await http.GetFromJsonAsync<JsonElement>($"/api/v1/message/{summary.GetProperty("ID").GetString()}", Token);
        full.GetProperty("Text").GetString()!.ShouldContain(Message.TextBody);
        full.GetProperty("HTML").GetString()!.ShouldContain(Message.HtmlBody);
    }

    /// <summary>The ACS sender posts the message to the service endpoint.</summary>
    [Fact]
    public async Task AcsSenderSubmitsTheMessage()
    {
        using var handler = new AcsHandler();
        var clientOptions = new EmailClientOptions { Transport = new HttpClientTransport(handler) };
        var key = Convert.ToBase64String(new byte[32]);
        var client = new EmailClient($"endpoint=https://acs.example.test/;accesskey={key}", clientOptions);
        var options = Options.Create(new EmailOptions { Provider = "acs", From = "no-reply@headroom.test" });

        await new AcsEmailSender(client, options).SendAsync(Message, Token);

        var body = handler.Bodies.ShouldHaveSingleItem();
        body.ShouldContain(Message.To);
        body.ShouldContain(Message.Subject);
        body.ShouldContain(Message.TextBody);
        body.ShouldContain("no-reply@headroom.test");
    }

    /// <summary>The outbox delivers queued mail and survives a failing send.</summary>
    [Fact]
    public async Task OutboxDeliversAndSurvivesFailures()
    {
        var sender = new FlakySender();
        await using var provider = new ServiceCollection().AddSingleton<IEmailSender>(sender).BuildServiceProvider();
        using var outbox = new BackgroundEmailOutbox(provider, NullLogger<BackgroundEmailOutbox>.Instance);
        await outbox.StartAsync(Token);

        outbox.Enqueue(Message with { Subject = "fails" });
        outbox.Enqueue(Message);

        (await sender.Delivered.Task.WaitAsync(TimeSpan.FromSeconds(10), Token)).Subject.ShouldBe(Message.Subject);
        await outbox.StopAsync(Token);
    }

    private sealed class FlakySender : IEmailSender
    {
        public TaskCompletionSource<EmailMessage> Delivered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
        {
            if (message.Subject == "fails")
            {
                throw new InvalidOperationException("smtp down");
            }

            Delivered.TrySetResult(message);
            return Task.CompletedTask;
        }
    }

    private sealed class AcsHandler : HttpMessageHandler
    {
        public List<string> Bodies { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Bodies.Add(Encoding.UTF8.GetString(await request.Content!.ReadAsByteArrayAsync(cancellationToken)));
            var response = new HttpResponseMessage(HttpStatusCode.Accepted)
            {
                Content = new StringContent("{\"id\":\"operation-1\",\"status\":\"Running\"}", Encoding.UTF8, "application/json"),
            };
            response.Headers.Add("Operation-Location", "https://acs.example.test/emails/operations/operation-1");
            return response;
        }
    }
}
