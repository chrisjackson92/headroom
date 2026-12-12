// Request validators for /api/connections (CON-002 §3).
using FluentValidation;

namespace Headroom.Application.Features.Connections;

/// <summary>Rules for <see cref="LinkTokenRequest"/>.</summary>
public sealed class LinkTokenRequestValidator : AbstractValidator<LinkTokenRequest>
{
    /// <summary>Creates the rules.</summary>
    public LinkTokenRequestValidator()
    {
        RuleFor(x => x.Provider).IsInEnum();
        RuleFor(x => x.Environment).IsInEnum();
        RuleFor(x => x.ConnectionId).NotEqual(Guid.Empty).When(x => x.ConnectionId is not null);
    }
}

/// <summary>Rules for <see cref="ExchangeRequest"/>.</summary>
public sealed class ExchangeRequestValidator : AbstractValidator<ExchangeRequest>
{
    private const int MaxTokenLength = 512;
    private const int MaxInstitutionIdLength = 64;
    private const int MaxInstitutionNameLength = 200;

    /// <summary>Creates the rules.</summary>
    public ExchangeRequestValidator()
    {
        RuleFor(x => x.Provider).IsInEnum();
        RuleFor(x => x.Environment).IsInEnum();
        RuleFor(x => x.PublicToken).NotEmpty().MaximumLength(MaxTokenLength);
        RuleFor(x => x.InstitutionId).NotEmpty().MaximumLength(MaxInstitutionIdLength);
        RuleFor(x => x.InstitutionName).NotEmpty().MaximumLength(MaxInstitutionNameLength)
            .Must(n => !n.Any(char.IsControl)).WithMessage("'{PropertyName}' must not contain control characters.");
    }
}
