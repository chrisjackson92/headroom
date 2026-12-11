// SECURITY-CRITICAL: requires independent review
// Jobs process one user at a time inside a dedicated DI scope and set that user here, so the normal
// per-user query filter applies. This avoids IgnoreQueryFilters() in job code (BLU-003 §4.4).
using Headroom.Application.Abstractions;

namespace Headroom.Application.Jobs;

/// <summary>
/// The <see cref="ICurrentUser"/> for the jobs host. Starts with no user (user-owned queries return nothing);
/// <see cref="UserBatchProcessor"/> enters exactly one user per DI scope.
/// </summary>
public sealed class JobUserContext : ICurrentUser
{
    /// <inheritdoc />
    public Guid? UserId { get; private set; }

    /// <summary>Scopes this DI scope to <paramref name="userId"/>. Can be called once per scope.</summary>
    /// <param name="userId">User being processed.</param>
    /// <exception cref="InvalidOperationException">A user was already entered in this scope.</exception>
    public void Enter(Guid userId)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("User ID must not be empty.", nameof(userId));
        }

        if (UserId is not null)
        {
            throw new InvalidOperationException("A job scope can only act for one user.");
        }

        UserId = userId;
    }
}
