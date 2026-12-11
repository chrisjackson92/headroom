// SECURITY-CRITICAL: requires independent review
// Issues and clears the session and two-factor cookies. Whenever the signed-in identity changes, the XSRF-TOKEN
// cookie is re-issued, because an antiforgery token is bound to the identity it was created for.
using System.Security.Claims;
using Headroom.Application.Abstractions;
using Headroom.Infrastructure.Persistence.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;

namespace Headroom.Api.Auth;

/// <summary>Cookie-backed <see cref="ISessionManager"/>.</summary>
internal sealed class SessionManager(
    IHttpContextAccessor accessor,
    SignInManager<User> signIn,
    UserManager<User> users,
    XsrfCookie xsrf,
    TimeProvider time) : ISessionManager
{
    private const string StampClaim = "hr:stamp";

    private HttpContext Http => accessor.HttpContext
        ?? throw new InvalidOperationException("Sessions exist only inside a request.");

    /// <inheritdoc />
    public async Task SignInAsync(Guid userId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await IssueAsync(userId, time.GetUtcNow());
        await Http.SignOutAsync(IdentityConstants.TwoFactorUserIdScheme);
    }

    /// <inheritdoc />
    public Task RefreshAsync(Guid userId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return IssueAsync(userId, SessionValidator.ReadAuthTime(Http.User) ?? time.GetUtcNow());
    }

    /// <inheritdoc />
    public async Task BeginMfaAsync(UserAccount user)
    {
        ArgumentNullException.ThrowIfNull(user);
        if (Http.User.Identity?.IsAuthenticated == true)
        {
            await SignOutAsync();
        }

        var identity = new ClaimsIdentity(IdentityConstants.TwoFactorUserIdScheme);
        identity.AddClaim(new Claim(ClaimTypes.Name, user.Id.ToString()));
        identity.AddClaim(new Claim(StampClaim, user.SecurityStamp));
        await Http.SignInAsync(IdentityConstants.TwoFactorUserIdScheme, new ClaimsPrincipal(identity));
    }

    /// <inheritdoc />
    public async Task<PendingMfa?> GetPendingMfaAsync()
    {
        var result = await Http.AuthenticateAsync(IdentityConstants.TwoFactorUserIdScheme);
        var stamp = result.Principal?.FindFirstValue(StampClaim);
        return Guid.TryParse(result.Principal?.FindFirstValue(ClaimTypes.Name), out var userId) && stamp is not null
            ? new PendingMfa(userId, stamp)
            : null;
    }

    /// <inheritdoc />
    public async Task SignOutAsync()
    {
        await Http.SignOutAsync(IdentityConstants.ApplicationScheme);
        await Http.SignOutAsync(IdentityConstants.TwoFactorUserIdScheme);
        Http.User = new ClaimsPrincipal(new ClaimsIdentity());
        xsrf.Issue(Http);
    }

    private async Task IssueAsync(Guid userId, DateTimeOffset authTime)
    {
        var user = await users.FindByIdAsync(userId.ToString())
            ?? throw new InvalidOperationException("Cannot issue a session for a missing user.");
        var principal = await SessionValidator.CreatePrincipalAsync(signIn, user, authTime);
        var properties = new AuthenticationProperties { IsPersistent = false };
        properties.Items[SessionValidator.ValidatedAtKey] = SessionValidator.Format(time.GetUtcNow());

        await Http.SignInAsync(IdentityConstants.ApplicationScheme, principal, properties);
        Http.User = principal;
        xsrf.Issue(Http);
    }
}
