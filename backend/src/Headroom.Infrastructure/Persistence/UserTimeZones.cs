using Headroom.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Headroom.Infrastructure.Persistence;

/// <summary>Reads a user's time zone. <c>users</c> is not user-scoped, so no filter is bypassed.</summary>
public sealed class UserTimeZones(AppDbContext db) : IUserTimeZones
{
    /// <inheritdoc />
    public async Task<TimeZoneInfo> GetAsync(Guid userId, CancellationToken cancellationToken)
    {
        var ids = await db.Database
            .SqlQuery<string>($"SELECT time_zone AS \"Value\" FROM users WHERE id = {userId}")
            .ToListAsync(cancellationToken);
        if (ids.Count == 0)
        {
            return TimeZoneInfo.Utc;
        }

        return TimeZoneInfo.TryFindSystemTimeZoneById(ids[0], out var zone) ? zone : TimeZoneInfo.Utc;
    }
}
