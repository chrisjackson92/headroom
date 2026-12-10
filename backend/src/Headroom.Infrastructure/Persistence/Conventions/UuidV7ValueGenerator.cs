using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.ValueGeneration;

namespace Headroom.Infrastructure.Persistence.Conventions;

/// <summary>
/// Generates UUID v7 keys app-side (BLU-002 §1.1): time-sortable for index locality, not guessable.
/// The database default <c>gen_random_uuid()</c> is only a fallback for raw SQL inserts.
/// </summary>
public sealed class UuidV7ValueGenerator : ValueGenerator<Guid>
{
    /// <inheritdoc />
    public override bool GeneratesTemporaryValues => false;

    /// <inheritdoc />
    public override Guid Next(EntityEntry entry) => Guid.CreateVersion7();
}
