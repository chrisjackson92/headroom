using System.Data.Common;
using Microsoft.EntityFrameworkCore;

namespace Headroom.Application.Common;

/// <summary>Recognizes database errors without referencing the Npgsql driver (Application stays provider-free).</summary>
public static class DbErrors
{
    /// <summary>PostgreSQL SQLSTATE for <c>unique_violation</c>.</summary>
    public const string UniqueViolation = "23505";

    /// <summary>Whether <paramref name="exception"/> is a unique-constraint violation, optionally of one named constraint or index.</summary>
    /// <param name="exception">The exception from <c>SaveChangesAsync</c>.</param>
    /// <param name="constraint">Constraint or index name that must be mentioned, or <c>null</c> for any.</param>
    /// <returns><c>true</c> for a matching unique violation.</returns>
    public static bool IsUniqueViolation(DbUpdateException exception, string? constraint = null)
    {
        ArgumentNullException.ThrowIfNull(exception);
        return exception.InnerException is DbException { SqlState: UniqueViolation } inner
            && (constraint is null || inner.Message.Contains(constraint, StringComparison.Ordinal));
    }
}
