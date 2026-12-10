using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Headroom.Infrastructure.Persistence;

/// <summary>
/// Maintains <c>created_at</c> and <c>updated_at</c> from <see cref="TimeProvider"/> (BLU-002 §3: "maintained
/// by an EF Core SaveChanges interceptor, not a trigger"). Applies to any entity that has those properties.
/// </summary>
public sealed class TimestampInterceptor(TimeProvider time) : SaveChangesInterceptor
{
    private const string CreatedAt = "CreatedAt";
    private const string UpdatedAt = "UpdatedAt";

    /// <inheritdoc />
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Stamp(eventData.Context);
        return result;
    }

    /// <inheritdoc />
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        Stamp(eventData.Context);
        return ValueTask.FromResult(result);
    }

    private void Stamp(DbContext? context)
    {
        if (context is null)
        {
            return;
        }

        var now = time.GetUtcNow();
        foreach (var entry in context.ChangeTracker.Entries())
        {
            if (entry.State == EntityState.Added)
            {
                SetIfPresent(entry, CreatedAt, now, onlyWhenDefault: true);
                SetIfPresent(entry, UpdatedAt, now, onlyWhenDefault: false);
            }
            else if (entry.State == EntityState.Modified)
            {
                SetIfPresent(entry, UpdatedAt, now, onlyWhenDefault: false);
            }
        }
    }

    private static void SetIfPresent(EntityEntry entry, string propertyName, DateTimeOffset now, bool onlyWhenDefault)
    {
        if (entry.Metadata.FindProperty(propertyName) is not { ClrType: var type } || type != typeof(DateTimeOffset))
        {
            return;
        }

        var property = entry.Property(propertyName);
        if (onlyWhenDefault && property.CurrentValue is DateTimeOffset existing && existing != default)
        {
            return;
        }

        property.CurrentValue = now;
    }
}
