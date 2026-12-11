using Headroom.Domain.Common;
using Microsoft.AspNetCore.Identity;

namespace Headroom.Infrastructure.Persistence.Identity;

/// <summary>
/// The <c>users</c> row: ASP.NET Core Identity columns plus Headroom additions (BLU-002 §3.1).
/// Lives in Infrastructure because it derives from <see cref="IdentityUser{TKey}"/>; the Domain stays
/// dependency-free (BLU-003 §1.2 rule 1). Application code reaches user data through ports.
/// </summary>
public sealed class User : IdentityUser<Guid>, IHasTimestamps
{
    /// <summary>IANA zone used when no other value is given (BLU-002 §3.1).</summary>
    public const string DefaultTimeZone = "America/New_York";

    /// <summary>Display name, at most 80 characters.</summary>
    public required string DisplayName { get; set; }

    /// <summary>IANA time zone ID; validated against <see cref="TimeZoneInfo"/> in the app.</summary>
    public string TimeZone { get; set; } = DefaultTimeZone;

    /// <summary>The nightly-reset demo user.</summary>
    public bool IsDemo { get; set; }

    /// <summary>Admin-set allowlist flag for production providers.</summary>
    public bool RealLinkingEnabled { get; set; }

    /// <summary>Lockouts within the trailing 24 hours (CON-001 §2.4).</summary>
    public short LockoutCount { get; set; }

    /// <summary>When the last lockout started.</summary>
    public DateTimeOffset? LastLockoutAt { get; set; }

    /// <inheritdoc />
    public DateTimeOffset CreatedAt { get; set; }

    /// <inheritdoc />
    public DateTimeOffset UpdatedAt { get; set; }
}

/// <summary>An Identity role (<c>roles</c>). The only role is <c>admin</c> (BLU-002-SD §2.4).</summary>
public sealed class Role : IdentityRole<Guid>
{
    /// <summary>Name of the admin role.</summary>
    public const string Admin = "admin";
}
