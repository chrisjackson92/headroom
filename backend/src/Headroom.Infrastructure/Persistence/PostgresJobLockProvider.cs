// Global per-job lock (GOV-008 §8, BLU-003 §8): a session-level Postgres advisory lock held on a dedicated,
// non-pooled connection for the duration of the run. If the process dies, the connection closes and
// Postgres releases the lock. Key: hashtextextended('job:' || name, 0).
using Headroom.Application.Jobs;
using Headroom.Infrastructure.Configuration;
using Microsoft.Extensions.Options;
using Npgsql;

namespace Headroom.Infrastructure.Persistence;

/// <summary>Postgres advisory-lock implementation of <see cref="IJobLockProvider"/>.</summary>
public sealed class PostgresJobLockProvider(IOptions<DatabaseOptions> database) : IJobLockProvider
{
    /// <inheritdoc />
    public async Task<IAsyncDisposable?> TryAcquireAsync(string jobName, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(jobName);
        var connection = new NpgsqlConnection(PersistenceSetup.WithoutPooling(database.Value.Headroom));
        try
        {
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand("SELECT pg_try_advisory_lock(hashtextextended(@key, 0))", connection);
            command.Parameters.AddWithValue("key", LockKey(jobName));
            var acquired = (bool)(await command.ExecuteScalarAsync(cancellationToken))!;
            if (acquired)
            {
                return new Handle(connection, LockKey(jobName));
            }

            await connection.DisposeAsync();
            return null;
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }

    private static string LockKey(string jobName) => $"job:{jobName}";

    private sealed class Handle(NpgsqlConnection connection, string key) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            await using (connection)
            {
                await using var command = new NpgsqlCommand("SELECT pg_advisory_unlock(hashtextextended(@key, 0))", connection);
                command.Parameters.AddWithValue("key", key);
                await command.ExecuteScalarAsync(CancellationToken.None);
            }
        }
    }
}
