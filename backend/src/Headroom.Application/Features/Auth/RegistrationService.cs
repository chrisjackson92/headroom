// SECURITY-CRITICAL: requires independent review
// Registration and email confirmation (CON-001 §2.5). Nothing here may let a caller tell whether an email has an
// account: same status, same body, same slow work (breach check and password hash) on both branches.
// BLU-002 §3.17 has no event type for registration or confirmation, so none is audited (SPR-002-BE Blockers).
using Headroom.Application.Abstractions;
using Headroom.Application.Exceptions;

namespace Headroom.Application.Features.Auth;

/// <summary>Sign-up flows.</summary>
public sealed class RegistrationService(IUserAccounts accounts, IPwnedPasswordChecker pwned, IAccountMailer mailer)
{
    /// <summary>The only body <c>register</c> returns.</summary>
    public static readonly AcceptedDto RegisterAccepted =
        new("If the address can be used, we have sent it an email with the next step.");

    /// <summary>The only body <c>resend-confirmation</c> returns.</summary>
    public static readonly AcceptedDto ResendAccepted =
        new("If that account needs confirming, we have sent it a new link.");

    /// <summary>Creates an unconfirmed account, or tells the existing owner someone tried.</summary>
    /// <param name="request">Validated registration.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns><see cref="RegisterAccepted"/>.</returns>
    public async Task<AcceptedDto> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        await pwned.EnsureNotBreachedAsync(request.Password, "password", cancellationToken);

        var email = request.Email.Trim();
        var existing = await accounts.FindByEmailAsync(email, cancellationToken);
        Guid? created = null;
        if (existing is null)
        {
            created = await accounts.CreateAsync(
                email, request.Password, request.DisplayName.Trim(), request.TimeZone, cancellationToken);
        }
        else
        {
            accounts.SimulatePasswordWork(request.Password);
        }

        if (created is { } userId)
        {
            var token = await accounts.CreateEmailConfirmationTokenAsync(userId, cancellationToken);
            mailer.QueueEmailConfirmation(email, userId, token);
        }
        else if (existing is not { IsDemo: true })
        {
            mailer.QueueAlreadyRegistered(existing?.Email ?? email);
        }

        return RegisterAccepted;
    }

    /// <summary>Confirms an email address. The link works once.</summary>
    /// <param name="request">User and token.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task.</returns>
    /// <exception cref="InvalidTokenException">Unknown user, bad or expired token, or already confirmed.</exception>
    public async Task ConfirmEmailAsync(ConfirmEmailRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var user = await accounts.FindByIdAsync(request.UserId, cancellationToken);
        if (user is null || user.EmailConfirmed || !await accounts.ConfirmEmailAsync(user.Id, request.Token, cancellationToken))
        {
            throw new InvalidTokenException("This confirmation link is invalid or has expired.");
        }
    }

    /// <summary>Sends a new confirmation link to an unconfirmed account.</summary>
    /// <param name="request">Email.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns><see cref="ResendAccepted"/>.</returns>
    public async Task<AcceptedDto> ResendConfirmationAsync(ResendConfirmationRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var user = await accounts.FindByEmailAsync(request.Email.Trim(), cancellationToken);
        if (user is { EmailConfirmed: false, IsDemo: false })
        {
            var token = await accounts.CreateEmailConfirmationTokenAsync(user.Id, cancellationToken);
            mailer.QueueEmailConfirmation(user.Email, user.Id, token);
        }

        return ResendAccepted;
    }
}
