namespace Headroom.Domain.Common;

/// <summary>
/// Marks an entity that belongs to exactly one user through a non-null <c>user_id</c> column.
/// Every implementing entity gets the per-user EF Core global query filter (BLU-002 §1.1, BLU-003 §4.4).
/// </summary>
public interface IUserOwned
{
    /// <summary>The owning user's ID. Never taken from client input (BLU-003 §1.2 hard rule 4).</summary>
    Guid UserId { get; }
}
