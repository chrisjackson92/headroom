// SECURITY-CRITICAL: requires independent review
// Identity stores recovery codes as plain text. This store keeps only SHA-256 hashes (salted with the user ID) in
// user_tokens; redemption hashes the candidate and consumes the match. The codes are random (about 47 bits each),
// single-use and behind the lockout policy, so a fast hash is adequate.
using System.Security.Cryptography;
using System.Text;
using Headroom.Infrastructure.Persistence;
using Headroom.Infrastructure.Persistence.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

namespace Headroom.Infrastructure.Identity;

/// <summary>The EF user store with hashed recovery codes.</summary>
public sealed class HashedRecoveryCodeUserStore(AppDbContext context, IdentityErrorDescriber? describer = null)
    : UserStore<User, Role, AppDbContext, Guid>(context, describer)
{
    /// <inheritdoc />
    public override Task ReplaceCodesAsync(User user, IEnumerable<string> recoveryCodes, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(user);
        return base.ReplaceCodesAsync(user, recoveryCodes.Select(code => Hash(user.Id, code)).ToList(), cancellationToken);
    }

    /// <inheritdoc />
    public override Task<bool> RedeemCodeAsync(User user, string code, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(user);
        ArgumentNullException.ThrowIfNull(code);
        return base.RedeemCodeAsync(user, Hash(user.Id, code), cancellationToken);
    }

    private static string Hash(Guid userId, string code) => Convert.ToHexString(
        SHA256.HashData(Encoding.UTF8.GetBytes($"{userId:N}:{code.Trim().ToUpperInvariant()}")));
}
