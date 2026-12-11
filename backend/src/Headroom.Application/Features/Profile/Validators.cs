// Request validators for /api/me (CON-002 §2).
using FluentValidation;
using Headroom.Application.Common;
using Headroom.Application.Features.Auth;

namespace Headroom.Application.Features.Profile;

/// <summary>Rules for <see cref="UpdateMeRequest"/>: only supplied fields are checked.</summary>
public sealed class UpdateMeRequestValidator : AbstractValidator<UpdateMeRequest>
{
    /// <summary>Creates the rules.</summary>
    public UpdateMeRequestValidator()
    {
        When(x => x.DisplayName is not null, () => RuleFor(x => x.DisplayName!).DisplayNameRules().OverridePropertyName("displayName"));
        When(x => x.TimeZone is not null, () => RuleFor(x => x.TimeZone!).IanaTimeZone().OverridePropertyName("timeZone"));
    }
}

/// <summary>Rules for <see cref="ChangePasswordRequest"/>.</summary>
public sealed class ChangePasswordRequestValidator : AbstractValidator<ChangePasswordRequest>
{
    /// <summary>Creates the rules.</summary>
    public ChangePasswordRequestValidator()
    {
        RuleFor(x => x.CurrentPassword).NotEmpty().MaximumLength(PasswordRules.MaxLength);
        RuleFor(x => x.NewPassword).NewPasswordRules();
    }
}

/// <summary>Rules for <see cref="MfaCodeRequest"/>.</summary>
public sealed class MfaCodeRequestValidator : AbstractValidator<MfaCodeRequest>
{
    private const int MaxCodeLength = 32;

    /// <summary>Creates the rules.</summary>
    public MfaCodeRequestValidator() => RuleFor(x => x.Code).NotEmpty().MaximumLength(MaxCodeLength);
}

/// <summary>Rules for <see cref="MfaDisableRequest"/>.</summary>
public sealed class MfaDisableRequestValidator : AbstractValidator<MfaDisableRequest>
{
    private const int MaxCodeLength = 32;

    /// <summary>Creates the rules.</summary>
    public MfaDisableRequestValidator()
    {
        RuleFor(x => x.Password).NotEmpty().MaximumLength(PasswordRules.MaxLength);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(MaxCodeLength);
    }
}
