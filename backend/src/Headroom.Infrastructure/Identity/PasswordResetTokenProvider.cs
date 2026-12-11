// SECURITY-CRITICAL: requires independent review
// Reset tokens get a shorter lifetime than confirmation tokens. Both are Identity data-protection tokens bound to
// the security stamp, so a successful reset (which rotates the stamp) makes the token single-use.
using Headroom.Infrastructure.Persistence.Identity;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Headroom.Infrastructure.Identity;

/// <summary>Options of the password reset token.</summary>
public sealed class PasswordResetTokenOptions : DataProtectionTokenProviderOptions
{
    /// <summary>Provider name.</summary>
    public const string ProviderName = "HeadroomPasswordReset";

    /// <summary>Creates the options: one-hour lifetime.</summary>
    public PasswordResetTokenOptions()
    {
        Name = ProviderName;
        TokenLifespan = TimeSpan.FromHours(1);
    }
}

/// <summary>Data-protection token provider for password resets.</summary>
public sealed class PasswordResetTokenProvider(
    IDataProtectionProvider dataProtection,
    IOptions<PasswordResetTokenOptions> options,
    ILogger<PasswordResetTokenProvider> logger)
    : DataProtectorTokenProvider<User>(dataProtection, options, logger);
