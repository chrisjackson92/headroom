// SECURITY-CRITICAL: requires independent review
// Per-request session checks (CON-001 §2.1): 12-hour absolute lifetime from sign-in, and the security stamp is
// re-checked every 5 minutes. Decision: Identity's SecurityStampValidator is not used because it measures its
// interval from the cookie's issue time, which moves on every renewal, and it drops the sign-in time claim.
using System.Globalization;
using System.Security.Claims;
using Headroom.Infrastructure.Persistence.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;

namespace Headroom.Api.Auth;

/// <summary>Cookie validation.</summary>
internal static class SessionValidator
{
    /// <summary>Claim holding the sign-in instant (Unix seconds).</summary>
    public const string AuthTimeClaim = "auth_time";

    /// <summary>Ticket property holding when the security stamp was last checked (Unix seconds).</summary>
    public const string ValidatedAtKey = "hr.validated_at";

    /// <summary>Absolute session lifetime.</summary>
    public static readonly TimeSpan AbsoluteLifetime = TimeSpan.FromHours(12);

    /// <summary>How often the security stamp is compared with the database.</summary>
    public static readonly TimeSpan StampInterval = TimeSpan.FromMinutes(5);

    public static async Task ValidateAsync(CookieValidatePrincipalContext context)
    {
        var now = (context.Options.TimeProvider ?? TimeProvider.System).GetUtcNow();
        if (ReadAuthTime(context.Principal) is not { } authTime || now - authTime >= AbsoluteLifetime)
        {
            await RejectAsync(context);
            return;
        }

        context.Properties.Items.TryGetValue(ValidatedAtKey, out var stored);
        if (Parse(stored) is { } validatedAt && now - validatedAt < StampInterval)
        {
            return;
        }

        var signIn = context.HttpContext.RequestServices.GetRequiredService<SignInManager<User>>();
        var user = await signIn.ValidateSecurityStampAsync(context.Principal);
        if (user is null)
        {
            await RejectAsync(context);
            return;
        }

        // Rebuilt from the database so role and flag changes take effect, keeping the original sign-in time.
        context.ReplacePrincipal(await CreatePrincipalAsync(signIn, user, authTime));
        context.Properties.Items[ValidatedAtKey] = Format(now);
        context.ShouldRenew = true;
    }

    public static async Task<ClaimsPrincipal> CreatePrincipalAsync(SignInManager<User> signIn, User user, DateTimeOffset authTime)
    {
        var principal = await signIn.CreateUserPrincipalAsync(user);
        ((ClaimsIdentity)principal.Identity!).AddClaim(new Claim(AuthTimeClaim, Format(authTime)));
        return principal;
    }

    public static DateTimeOffset? ReadAuthTime(ClaimsPrincipal? principal) => Parse(principal?.FindFirstValue(AuthTimeClaim));

    public static string Format(DateTimeOffset instant) => instant.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);

    private static DateTimeOffset? Parse(string? value) =>
        long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var seconds)
            ? DateTimeOffset.FromUnixTimeSeconds(seconds)
            : null;

    private static async Task RejectAsync(CookieValidatePrincipalContext context)
    {
        context.RejectPrincipal();
        await context.HttpContext.SignOutAsync(context.Scheme.Name);
    }
}
