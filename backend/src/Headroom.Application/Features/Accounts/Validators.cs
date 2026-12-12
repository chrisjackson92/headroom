// Request validators for /api/accounts (CON-002 §4).
using FluentValidation;

namespace Headroom.Application.Features.Accounts;

/// <summary>Rules for <see cref="UpdateAccountRequest"/>: only supplied fields are checked.</summary>
public sealed class UpdateAccountRequestValidator : AbstractValidator<UpdateAccountRequest>
{
    /// <summary>Longest account name.</summary>
    public const int MaxNameLength = 100;

    /// <summary>Creates the rules.</summary>
    public UpdateAccountRequestValidator() =>
        When(x => x.Name is not null, () => RuleFor(x => x.Name!)
            .Must(n => n.Trim().Length > 0).WithMessage("'name' must not be empty.")
            .MaximumLength(MaxNameLength)
            .Must(n => !n.Any(char.IsControl)).WithMessage("'name' must not contain control characters.")
            .OverridePropertyName("name"));
}
