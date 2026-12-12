// Idempotency-Key handling (CON-001 §8, EVO-002). The key row is inserted first, so two concurrent requests with
// one key cannot both run: the loser sees the unique violation and reads the winner's row.
//   same key, different request hash -> 422 on idempotencyKey
//   same key, still running          -> 409 conflict
//   same key, finished               -> the stored answer, without running again
// A failed attempt removes its key so the client can retry with the same key.
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Headroom.Application.Abstractions;
using Headroom.Application.Common;
using Headroom.Application.Exceptions;
using Headroom.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Headroom.Application.Features.Connections;

/// <summary>Runs an operation at most once per user and <c>Idempotency-Key</c>.</summary>
public sealed class IdempotencyService(IAppDbContext db, ICurrentUser currentUser, TimeProvider time)
{
    /// <summary>A key that was never finished is treated as abandoned (crash) after this long.</summary>
    public static readonly TimeSpan AbandonedAfter = TimeSpan.FromMinutes(5);

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) },
    };

    /// <summary>Hash of method, path and body (BLU-002 §3.18).</summary>
    /// <param name="method">HTTP method.</param>
    /// <param name="path">Route.</param>
    /// <param name="body">The request body as an object; serialized canonically.</param>
    /// <returns>Lowercase hex SHA-256.</returns>
    public static string HashRequest(string method, string path, object body) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes($"{method} {path}\n{JsonSerializer.Serialize(body, Json)}")));

    /// <summary>Runs <paramref name="work"/> once for the key; replays its stored result afterwards.</summary>
    /// <typeparam name="T">Response body type.</typeparam>
    /// <param name="key">The client key.</param>
    /// <param name="requestHash">See <see cref="HashRequest"/>.</param>
    /// <param name="successStatus">Status stored with the body.</param>
    /// <param name="work">The operation. It must not leave unsaved entities behind when it throws.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The body, either fresh or replayed.</returns>
    /// <exception cref="DomainValidationException">The key was used with a different request.</exception>
    /// <exception cref="ConflictException">The same request is still running.</exception>
    public async Task<T> ExecuteAsync<T>(
        Guid key, string requestHash, short successStatus, Func<Task<T>> work, CancellationToken cancellationToken)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(work);
        var userId = currentUser.UserId ?? throw new InvalidOperationException("Idempotency needs a signed-in user.");

        for (var attempt = 0; attempt < 2; attempt++)
        {
            var row = new IdempotencyKey { UserId = userId, Key = key, RequestHash = requestHash, CreatedAt = time.GetUtcNow() };
            db.IdempotencyKeys.Add(row);
            try
            {
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException ex) when (DbErrors.IsUniqueViolation(ex))
            {
                db.IdempotencyKeys.Remove(row);
                var replay = await TryReplayAsync<T>(key, requestHash, cancellationToken);
                if (replay is not null)
                {
                    return replay;
                }

                continue;
            }

            return await RunAsync(row, successStatus, work, cancellationToken);
        }

        throw new ConflictException("This request is already being processed.");
    }

    private async Task<T> RunAsync<T>(IdempotencyKey row, short status, Func<Task<T>> work, CancellationToken cancellationToken)
        where T : class
    {
        T result;
        try
        {
            result = await work();
        }
        catch
        {
            await ReleaseAsync(row);
            throw;
        }

        row.StatusCode = status;
        row.ResponseBody = JsonSerializer.Serialize(result, Json);
        await db.SaveChangesAsync(cancellationToken);
        return result;
    }

    private async Task ReleaseAsync(IdempotencyKey row)
    {
        // Runs while an exception is propagating, so it must not depend on the request token and must not throw.
        try
        {
            db.IdempotencyKeys.Remove(row);
            await db.SaveChangesAsync(CancellationToken.None);
        }
        catch (DbUpdateException)
        {
            // The row stays "in flight" and expires after AbandonedAfter.
        }
    }

    private async Task<T?> TryReplayAsync<T>(Guid key, string requestHash, CancellationToken cancellationToken)
        where T : class
    {
        var existing = await db.IdempotencyKeys.AsNoTracking().FirstOrDefaultAsync(k => k.Key == key, cancellationToken);
        if (existing is null)
        {
            return null; // released between our insert and our read; try again
        }

        if (!string.Equals(existing.RequestHash, requestHash, StringComparison.Ordinal))
        {
            throw DomainValidationException.ForField("idempotencyKey", "This key was already used for a different request.");
        }

        if (existing.StatusCode is not null && existing.ResponseBody is not null)
        {
            return JsonSerializer.Deserialize<T>(existing.ResponseBody, Json)
                ?? throw new InvalidOperationException("A stored idempotent response could not be read.");
        }

        if (time.GetUtcNow() - existing.CreatedAt > AbandonedAfter)
        {
            await db.IdempotencyKeys.Where(k => k.Key == key && k.StatusCode == null).ExecuteDeleteAsync(cancellationToken);
            return null;
        }

        throw new ConflictException("This request is already being processed.");
    }
}
