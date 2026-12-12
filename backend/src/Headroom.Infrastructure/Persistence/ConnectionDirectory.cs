// SECURITY-CRITICAL: requires independent review
// The one cross-user read of the webhook path. Plain EF queries cannot do it (the per-user filter would hide every
// row) and IgnoreQueryFilters is not allowed outside its allowlist, so this is a single parameterized SELECT that
// returns two IDs and nothing else (BLU-003 §4.4). Like UserDirectory, it takes no input into the SQL text.
using Headroom.Application.Abstractions;
using Headroom.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Headroom.Infrastructure.Persistence;

/// <summary>Finds a connection's owner by provider item.</summary>
public sealed class ConnectionDirectory(AppDbContext db) : IConnectionDirectory
{
    private const string Disconnected = "disconnected";

    /// <inheritdoc />
    public async Task<ConnectionOwner?> FindByItemAsync(ProviderCode provider, string itemId, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(itemId);
        var providerValue = Conventions.EnumDbValues.DbValue(typeof(ProviderCode).GetField(provider.ToString())!);
        var rows = await db.Database
            .SqlQuery<OwnerRow>(
                $"SELECT id AS connection_id, user_id FROM connections WHERE provider = {providerValue} AND external_item_id = {itemId} AND status <> {Disconnected} LIMIT 1")
            .ToListAsync(cancellationToken);
        return rows.Count == 0 ? null : new ConnectionOwner(rows[0].ConnectionId, rows[0].UserId);
    }

    private sealed record OwnerRow(Guid ConnectionId, Guid UserId);
}
