namespace Headroom.Domain.Common;

/// <summary>
/// Marks an entity with the BLU-002 §3 <c>[ts]</c> columns. Both values are maintained by the persistence
/// layer's <c>SaveChanges</c> interceptor from <see cref="TimeProvider"/>, never by a trigger.
/// </summary>
public interface IHasTimestamps
{
    /// <summary>UTC instant the row was inserted.</summary>
    DateTimeOffset CreatedAt { get; set; }

    /// <summary>UTC instant the row was last modified.</summary>
    DateTimeOffset UpdatedAt { get; set; }
}
