// Request validators for /api/auth (CON-001 §2.5, §3.1). Control characters are rejected in identifiers because
// PostgreSQL text cannot hold them all and they have no place in an email address.
using FluentValidation;
using Headroom.Application.Common;

namespace Headroom.Application.Features.Auth;

/// <summary>Rules for <see cref="RegisterRequest"/>.</summary>
public sealed class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    /// <summary>Creates the rules.</summary>
    public RegisterRequestValidator()
    {
        RuleFor(x => x.Email).EmailRules().EmailAddress();
        RuleFor(x => x.Password).NewPasswordRules();
        RuleFor(x => x.DisplayName).DisplayNameRules();
        RuleFor(x => x.TimeZone).IanaTimeZone();
    }
}

/// <summary>Rules for <see cref="ConfirmEmailRequest"/>.</summary>
public sealed class ConfirmEmailRequestValidator : AbstractValidator<ConfirmEmailRequest>
{
    /// <summary>Creates the rules.</summary>
    public ConfirmEmailRequestValidator() => RuleFor(x => x.Token).TokenRules();
}

/// <summary>Rules for <see cref="ResendConfirmationRequest"/>.</summary>
public sealed class ResendConfirmationRequestValidator : AbstractValidator<ResendConfirmationRequest>
{
    /// <summary>Creates the rules.</summary>
    public ResendConfirmationRequestValidator() => RuleFor(x => x.Email).EmailRules();
}

/// <summary>Rules for <see cref="LoginRequest"/>.</summary>
public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    /// <summary>Creates the rules.</summary>
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email).EmailRules();
        RuleFor(x => x.Password).NotEmpty().MaximumLength(PasswordRules.MaxLength);
    }
}

/// <summary>Rules for <see cref="LoginMfaRequest"/>.</summary>
public sealed class LoginMfaRequestValidator : AbstractValidator<LoginMfaRequest>
{
    private const int MaxCodeLength = 32;

    /// <summary>Creates the rules.</summary>
    public LoginMfaRequestValidator()
    {
        RuleFor(x => x.Code)
            .Must((request, code) => string.IsNullOrWhiteSpace(code) != string.IsNullOrWhiteSpace(request.RecoveryCode))
            .WithMessage("Provide exactly one of code and recoveryCode.");
        RuleFor(x => x.Code).MaximumLength(MaxCodeLength);
        RuleFor(x => x.RecoveryCode).MaximumLength(MaxCodeLength);
    }
}

/// <summary>Rules for <see cref="ForgotPasswordRequest"/>.</summary>
public sealed class ForgotPasswordRequestValidator : AbstractValidator<ForgotPasswordRequest>
{
    /// <summary>Creates the rules.</summary>
    public ForgotPasswordRequestValidator() => RuleFor(x => x.Email).EmailRules();
}

/// <summary>Rules for <see cref="ResetPasswordRequest"/>.</summary>
public sealed class ResetPasswordRequestValidator : AbstractValidator<ResetPasswordRequest>
{
    /// <summary>Creates the rules.</summary>
    public ResetPasswordRequestValidator()
    {
        RuleFor(x => x.Email).EmailRules();
        RuleFor(x => x.Token).TokenRules();
        RuleFor(x => x.NewPassword).NewPasswordRules();
    }
}
