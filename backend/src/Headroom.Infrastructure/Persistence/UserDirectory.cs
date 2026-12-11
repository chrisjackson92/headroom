using Headroom.Application.Jobs;
using Microsoft.EntityFrameworkCore;

namespace Headroom.Infrastructure.Persistence;

/// <summary>Keyset-paged user IDs for batch jobs. <c>users</c> is not user-scoped, so no filter is bypassed.</summary>
public sealed class UserDirectory(AppDbContext db) : IUserDirectory
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<Guid>> GetUserIdsAfterAsync(Guid? afterId, int take, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(take);
        var query = afterId is { } after
            ? db.Database.SqlQuery<Guid>($"SELECT id AS \"Value\" FROM users WHERE id > {after} ORDER BY id LIMIT {take}")
            : db.Database.SqlQuery<Guid>($"SELECT id AS \"Value\" FROM users ORDER BY id LIMIT {take}");
        return await query.ToListAsync(cancellationToken);
    }
}
