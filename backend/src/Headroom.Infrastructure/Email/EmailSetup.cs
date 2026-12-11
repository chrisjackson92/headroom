using Azure.Communication.Email;
using Headroom.Application.Abstractions;
using Headroom.Infrastructure.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Headroom.Infrastructure.Email;

/// <summary>Email registration.</summary>
public static class EmailSetup
{
    /// <summary>Registers the sender chosen by <c>Email:Provider</c>, the outbox and the account mailer.</summary>
    /// <param name="services">Service collection.</param>
    /// <returns>The same collection.</returns>
    public static IServiceCollection AddAccountEmail(this IServiceCollection services)
    {
        services.AddSingleton<IEmailSender>(sp =>
        {
            var options = sp.GetRequiredService<IOptions<EmailOptions>>();
            return options.Value.Provider == "acs"
                ? new AcsEmailSender(new EmailClient(options.Value.AcsConnectionString), options)
                : new SmtpEmailSender(options);
        });
        services.AddSingleton<BackgroundEmailOutbox>();
        services.AddSingleton<IEmailOutbox>(sp => sp.GetRequiredService<BackgroundEmailOutbox>());
        services.AddHostedService(sp => sp.GetRequiredService<BackgroundEmailOutbox>());
        services.AddScoped<IAccountMailer, AccountMailer>();
        return services;
    }
}
