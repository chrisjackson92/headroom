// SECURITY-CRITICAL: requires independent review
// The value returned here is the ONLY input to the per-user EF Core global query filter (BLU-003 §1.2 rule 4,
// BLU-002 §1.1). It must come from the authenticated principal (Api) or from the job runner's explicit
// per-user scope (Jobs). It must never come from request input.
namespace Headroom.Application.Abstractions;

/// <summary>The user on whose behalf the current unit of work runs.</summary>
public interface ICurrentUser
{
    /// <summary>
    /// The signed-in (or job-scoped) user's ID, or <c>null</c> when there is none. With <c>null</c>,
    /// user-owned queries return no rows.
    /// </summary>
    Guid? UserId { get; }
}
