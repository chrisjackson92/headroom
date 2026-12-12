// SECURITY-CRITICAL: requires independent review (decrypts the provider credential)
// The sync pipeline (CON-002 §3, BLU-003 §5). Reading guide:
//   * One advisory lock per connection, so a webhook, a button press and the scheduled job never overlap.
//   * The provider is read page by page; each page is applied and its cursor saved in ONE SaveChanges, so the
//     cursor only advances together with the data it covers. Replaying a page changes nothing.
//   * Transactions are matched on the provider ID. A posted transaction that names a pending one takes over the
//     pending row in place, so the user's category and notes survive and nothing is counted twice.
//   * Sync never writes category_id, category_source, notes, is_excluded or an account's display name:
//     those are the user's.
using Headroom.Application.Abstractions;
using Headroom.Application.Exceptions;
using Headroom.Application.Jobs;
using Headroom.Domain.Common;
using Headroom.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Headroom.Application.Features.Connections;

/// <summary>How a sync ended.</summary>
public enum SyncOutcome
{
    /// <summary>All pages were applied.</summary>
    Completed,

    /// <summary>Nothing was done: another sync holds the lock, or the connection cannot sync.</summary>
    Skipped,

    /// <summary>The provider needs the user to re-authenticate.</summary>
    ReauthRequired,

    /// <summary>The provider failed; the cursor is where the last good page left it.</summary>
    Failed,
}

/// <summary>What one sync changed.</summary>
/// <param name="ConnectionId">Connection.</param>
/// <param name="Outcome">Result.</param>
/// <param name="Added">New transactions.</param>
/// <param name="Modified">Updated transactions.</param>
/// <param name="Removed">Deleted transactions.</param>
public sealed record SyncSummary(Guid ConnectionId, SyncOutcome Outcome, int Added, int Modified, int Removed);

/// <summary>Runs after a successful sync. SPR-004 plugs categorization and recurring detection in here.</summary>
public interface IPostSyncHook
{
    /// <summary>Called once after the last page of a sync was saved.</summary>
    /// <param name="summary">What changed.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task.</returns>
    Task OnSyncedAsync(SyncSummary summary, CancellationToken cancellationToken);
}

/// <summary>The hook until categorization exists.</summary>
public sealed class NoopPostSyncHook : IPostSyncHook
{
    /// <inheritdoc />
    public Task OnSyncedAsync(SyncSummary summary, CancellationToken cancellationToken) => Task.CompletedTask;
}

/// <summary>Syncs one connection of the current user.</summary>
public sealed partial class ConnectionSyncService(
    IAppDbContext db,
    IAccountProviderResolver providers,
    IEnvelopeEncryptor encryption,
    IJobLockProvider locks,
    IPostSyncHook hook,
    TimeProvider time,
    ILogger<ConnectionSyncService> logger)
{
    /// <summary>Upper bound on pages per run, so a misbehaving provider cannot loop forever.</summary>
    public const int MaxPages = 200;

    /// <summary>Detail stored when the provider asks for re-authentication.</summary>
    public const string ReauthDetail = "ITEM_LOGIN_REQUIRED";

    /// <summary>Detail stored when the provider failed for any other reason.</summary>
    public const string UnavailableDetail = "provider_unavailable";

    /// <summary>Syncs the connection.</summary>
    /// <param name="connectionId">Connection of the current user.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The summary.</returns>
    public async Task<SyncSummary> SyncAsync(Guid connectionId, CancellationToken cancellationToken)
    {
        var handle = await locks.TryAcquireAsync($"sync:{connectionId:N}", cancellationToken);
        if (handle is null)
        {
            return new SyncSummary(connectionId, SyncOutcome.Skipped, 0, 0, 0);
        }

        await using (handle)
        {
            var connection = await db.Connections.FirstOrDefaultAsync(c => c.Id == connectionId, cancellationToken);
            if (connection is null || connection.Status is ConnectionStatus.Disconnected or ConnectionStatus.ReauthRequired)
            {
                return new SyncSummary(connectionId, SyncOutcome.Skipped, 0, 0, 0);
            }

            return await RunAsync(connection, cancellationToken);
        }
    }

    private async Task<SyncSummary> RunAsync(Connection connection, CancellationToken cancellationToken)
    {
        var counts = new Counts();
        try
        {
            var provider = providers.Resolve(connection.Provider, connection.Environment);
            var credential = new ProviderCredential(await encryption.DecryptAsync(
                new EncryptedSecret(connection.EncryptedCredential, connection.WrappedDataKey, connection.KeyVersion),
                ConnectionService.CredentialContext(connection.Id),
                cancellationToken));

            for (var page = 0; page < MaxPages; page++)
            {
                var batch = await provider.SyncAsync(credential, connection.SyncCursor, cancellationToken);
                await ApplyPageAsync(connection, batch, counts, cancellationToken);
                if (!batch.HasMore)
                {
                    break;
                }
            }
        }
        catch (ProviderReauthRequiredException)
        {
            return await FinishAsync(connection, ConnectionStatus.ReauthRequired, ReauthDetail, SyncOutcome.ReauthRequired, counts);
        }
        catch (Exception ex) when (ex is ProviderUnavailableException or System.Security.Cryptography.CryptographicException)
        {
            LogFailed(logger, ex.GetType().Name, connection.Id);
            return await FinishAsync(connection, ConnectionStatus.Error, UnavailableDetail, SyncOutcome.Failed, counts);
        }

        connection.LastSyncedAt = time.GetUtcNow();
        var summary = await FinishAsync(connection, ConnectionStatus.Active, null, SyncOutcome.Completed, counts);
        await hook.OnSyncedAsync(summary, cancellationToken);
        return summary;
    }

    private async Task<SyncSummary> FinishAsync(
        Connection connection, ConnectionStatus status, string? detail, SyncOutcome outcome, Counts counts)
    {
        connection.Status = status;
        connection.StatusDetail = detail;
        // Not tied to the request token: the outcome must be recorded even when the caller gave up.
        await db.SaveChangesAsync(CancellationToken.None);
        return new SyncSummary(connection.Id, outcome, counts.Added, counts.Modified, counts.Removed);
    }

    private async Task ApplyPageAsync(Connection connection, SyncBatch batch, Counts counts, CancellationToken cancellationToken)
    {
        var accounts = await db.Accounts.Where(a => a.ConnectionId == connection.Id).ToListAsync(cancellationToken);
        var byExternal = accounts.Where(a => a.ExternalAccountId is not null).ToDictionary(a => a.ExternalAccountId!, StringComparer.Ordinal);
        var now = time.GetUtcNow();
        foreach (var provided in batch.Accounts)
        {
            if (!byExternal.TryGetValue(provided.ExternalAccountId, out var account))
            {
                account = NewAccount(connection, provided);
                db.Accounts.Add(account);
                byExternal[provided.ExternalAccountId] = account;
            }

            ApplyAccount(account, provided, now);
        }

        var incoming = batch.Added.Concat(batch.Modified).ToList();
        var existing = await LoadExistingAsync(byExternal.Values.Select(a => a.Id).ToList(), incoming, batch.RemovedExternalIds, cancellationToken);

        // Added and modified go first so a posted transaction can take over its pending row before that row's removal arrives.
        ApplyTransactions(batch.Added, connection, byExternal, existing, counts);
        ApplyTransactions(batch.Modified, connection, byExternal, existing, counts);
        counts.Removed += RemoveTransactions(batch.RemovedExternalIds, existing);

        if (batch.NextCursor is not null)
        {
            connection.SyncCursor = batch.NextCursor;
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task<Dictionary<string, Transaction>> LoadExistingAsync(
        List<Guid> accountIds, List<ProviderTransaction> incoming, IReadOnlyList<string> removed, CancellationToken cancellationToken)
    {
        var ids = incoming.Select(t => t.ExternalId)
            .Concat(incoming.Where(t => t.PendingExternalId is not null).Select(t => t.PendingExternalId!))
            .Concat(removed)
            .Distinct(StringComparer.Ordinal)
            .ToList();
        if (ids.Count == 0)
        {
            return new Dictionary<string, Transaction>(StringComparer.Ordinal);
        }

        var rows = await db.Transactions
            .Where(t => accountIds.Contains(t.AccountId) && t.ExternalTransactionId != null && ids.Contains(t.ExternalTransactionId))
            .ToListAsync(cancellationToken);
        return rows.ToDictionary(t => t.ExternalTransactionId!, StringComparer.Ordinal);
    }

    private void ApplyTransactions(
        IReadOnlyList<ProviderTransaction> incoming,
        Connection connection,
        Dictionary<string, Account> accounts,
        Dictionary<string, Transaction> existing,
        Counts counts)
    {
        foreach (var tx in incoming)
        {
            if (tx.Amount == 0m || !accounts.TryGetValue(tx.ExternalAccountId, out var account))
            {
                continue; // BLU-002: amount is never zero; an unknown account has nowhere to live
            }

            var row = FindRow(tx, existing);
            if (row is null)
            {
                row = new Transaction { Id = Guid.CreateVersion7(), UserId = connection.UserId, AccountId = account.Id, Description = tx.Description };
                db.Transactions.Add(row);
                counts.Added++;
            }
            else
            {
                counts.Modified++;
                if (!string.Equals(row.ExternalTransactionId, tx.ExternalId, StringComparison.Ordinal))
                {
                    existing.Remove(row.ExternalTransactionId!); // the pending row becomes the posted one
                }
            }

            Copy(tx, row, account.Id);
            existing[tx.ExternalId] = row;
        }
    }

    private static Transaction? FindRow(ProviderTransaction tx, Dictionary<string, Transaction> existing)
    {
        if (existing.TryGetValue(tx.ExternalId, out var row))
        {
            return row;
        }

        return tx.PendingExternalId is not null && existing.TryGetValue(tx.PendingExternalId, out var pending) ? pending : null;
    }

    private int RemoveTransactions(IReadOnlyList<string> removed, Dictionary<string, Transaction> existing)
    {
        var count = 0;
        foreach (var id in removed)
        {
            if (existing.Remove(id, out var row))
            {
                db.Transactions.Remove(row);
                count++;
            }
        }

        return count;
    }

    private static void Copy(ProviderTransaction tx, Transaction row, Guid accountId)
    {
        row.AccountId = accountId;
        row.PendingExternalId = tx.PendingExternalId ?? (row.ExternalTransactionId == tx.ExternalId ? row.PendingExternalId : row.ExternalTransactionId);
        row.ExternalTransactionId = tx.ExternalId;
        row.IsPending = tx.IsPending;
        row.PostedDate = tx.PostedDate;
        row.AuthorizedDate = tx.AuthorizedDate;
        row.Amount = tx.Amount;
        row.Currency = tx.Currency;
        row.Description = tx.Description;
        row.MerchantName = tx.MerchantName;
        row.ProviderCategory = tx.ProviderCategory;
    }

    private static Account NewAccount(Connection connection, ProviderAccount a) => new()
    {
        Id = Guid.CreateVersion7(),
        UserId = connection.UserId,
        ConnectionId = connection.Id,
        ExternalAccountId = a.ExternalAccountId,
        Name = a.Name,
        IncludeInBudget = a.Type != AccountType.Investment,
    };

    private static void ApplyAccount(Account account, ProviderAccount provided, DateTimeOffset now)
    {
        // Name and the include/hidden flags are the user's after creation.
        account.OfficialName = provided.OfficialName;
        account.Mask = provided.Mask;
        account.Type = provided.Type;
        account.Subtype = provided.Subtype;
        account.Classification = provided.Classification;
        account.Currency = provided.Currency;
        account.CurrentBalance = provided.CurrentBalance;
        account.AvailableBalance = provided.AvailableBalance;
        account.CreditLimit = provided.CreditLimit;
        account.BalanceAsOf = provided.CurrentBalance is null ? account.BalanceAsOf : now;
    }

    [LoggerMessage(EventId = 5201, Level = LogLevel.Warning, Message = "Sync of connection {ConnectionId} failed: {ExceptionType}")]
    private static partial void LogFailed(ILogger logger, string exceptionType, Guid connectionId);

    private sealed class Counts
    {
        public int Added { get; set; }

        public int Modified { get; set; }

        public int Removed { get; set; }
    }
}
