using FluentValidation;
using Headroom.Application.Features.Auth;

namespace Headroom.Application.Common;

/// <summary>Field rules shared by the identity validators.</summary>
public static class ValidationRules
{
    private const int MaxEmailLength = 256;
    private const int MaxTokenLength = 2048;

    /// <summary>Column limit of <c>users.display_name</c> (BLU-002 §3.1).</summary>
    public const int MaxDisplayNameLength = 80;

    /// <summary>Required, bounded, no control characters.</summary>
    /// <typeparam name="T">Request type.</typeparam>
    /// <param name="rule">Rule builder.</param>
    /// <returns>The builder.</returns>
    public static IRuleBuilderOptions<T, string> EmailRules<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().MaximumLength(MaxEmailLength).NoControlCharacters();

    /// <summary>Required and bounded.</summary>
    /// <typeparam name="T">Request type.</typeparam>
    /// <param name="rule">Rule builder.</param>
    /// <returns>The builder.</returns>
    public static IRuleBuilderOptions<T, string> TokenRules<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().MaximumLength(MaxTokenLength);

    /// <summary>CON-001 §2.5: 12–128 characters, no composition rules.</summary>
    /// <typeparam name="T">Request type.</typeparam>
    /// <param name="rule">Rule builder.</param>
    /// <returns>The builder.</returns>
    public static IRuleBuilderOptions<T, string> NewPasswordRules<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty()
            .Length(PasswordRules.MinLength, PasswordRules.MaxLength)
            .WithMessage($"Use between {PasswordRules.MinLength} and {PasswordRules.MaxLength} characters.");

    /// <summary>Not blank, at most 80 characters.</summary>
    /// <typeparam name="T">Request type.</typeparam>
    /// <param name="rule">Rule builder.</param>
    /// <returns>The builder.</returns>
    public static IRuleBuilderOptions<T, string> DisplayNameRules<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().MaximumLength(MaxDisplayNameLength).NoControlCharacters();

    /// <summary>An IANA time zone ID known to the runtime (Windows IDs are rejected).</summary>
    /// <typeparam name="T">Request type.</typeparam>
    /// <param name="rule">Rule builder.</param>
    /// <returns>The builder.</returns>
    public static IRuleBuilderOptions<T, string> IanaTimeZone<T>(this IRuleBuilder<T, string> rule) =>
        rule.Must(IsIanaTimeZone).WithMessage("Use an IANA time zone, such as America/New_York.");

    private static bool IsIanaTimeZone(string? id) =>
        !string.IsNullOrWhiteSpace(id) && TimeZoneInfo.TryFindSystemTimeZoneById(id, out var zone) && zone.HasIanaId;

    private static IRuleBuilderOptions<T, string> NoControlCharacters<T>(this IRuleBuilder<T, string> rule) =>
        rule.Must(value => value is null || !value.Any(char.IsControl)).WithMessage("Remove control characters.");
}
