// Accounts (CON-002 §4). The sync owns balances and provider fields; the user owns the name and the three flags.
using Headroom.Application.Abstractions;
using Headroom.Application.Exceptions;
using Headroom.Domain.Common;
using Headroom.Domain.Entities;
using Headroom.Domain.NetWorth;
using Microsoft.EntityFrameworkCore;

namespace Headroom.Application.Features.Accounts;

/// <summary>The signed-in user's accounts.</summary>
public sealed class AccountService(IAppDbContext db)
{
    /// <summary>Lists accounts, hidden ones only on request.</summary>
    /// <param name="includeHidden">Include hidden accounts.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Accounts ordered by type then name.</returns>
    public async Task<IReadOnlyList<AccountDto>> ListAsync(bool includeHidden, CancellationToken cancellationToken)
    {
        var query = db.Accounts.AsNoTracking();
        if (!includeHidden)
        {
            query = query.Where(a => !a.IsHidden);
        }

        var accounts = await query.OrderBy(a => a.Type).ThenBy(a => a.Name).ToListAsync(cancellationToken);
        var connections = await LoadConnectionsAsync(cancellationToken);
        return accounts.Select(a => ToDto(a, connections)).ToList();
    }

    /// <summary>Gets one account.</summary>
    /// <param name="id">Account ID.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The account.</returns>
    /// <exception cref="NotFoundException">No such account for this user.</exception>
    public async Task<AccountDto> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var account = await db.Accounts.AsNoTracking().FirstOrDefaultAsync(a => a.Id == id, cancellationToken)
            ?? throw new NotFoundException("Account not found.");
        return ToDto(account, await LoadConnectionsAsync(cancellationToken));
    }

    /// <summary>Changes the user-owned fields; omitted fields stay as they are.</summary>
    /// <param name="id">Account ID.</param>
    /// <param name="request">Validated changes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The updated account.</returns>
    /// <exception cref="NotFoundException">No such account for this user.</exception>
    public async Task<AccountDto> UpdateAsync(Guid id, UpdateAccountRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var account = await db.Accounts.FirstOrDefaultAsync(a => a.Id == id, cancellationToken)
            ?? throw new NotFoundException("Account not found.");
        if (request.Name is not null)
        {
            account.Name = request.Name.Trim();
        }

        account.IncludeInNetWorth = request.IncludeInNetWorth ?? account.IncludeInNetWorth;
        account.IncludeInBudget = request.IncludeInBudget ?? account.IncludeInBudget;
        account.IsHidden = request.IsHidden ?? account.IsHidden;
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(account, await LoadConnectionsAsync(cancellationToken));
    }

    private async Task<Dictionary<Guid, Connection>> LoadConnectionsAsync(CancellationToken cancellationToken) =>
        await db.Connections.AsNoTracking().ToDictionaryAsync(c => c.Id, cancellationToken);

    private static AccountDto ToDto(Account a, Dictionary<Guid, Connection> connections)
    {
        Connection? connection = null;
        if (a.ConnectionId is { } connectionId)
        {
            connections.TryGetValue(connectionId, out connection);
        }

        // A removed connection keeps the institution name for the history that stays, but is no longer a live source.
        var live = connection is { Status: not ConnectionStatus.Disconnected } ? connection : null;
        return new AccountDto(
            a.Id,
            a.Name,
            a.Mask,
            a.Type,
            a.Subtype,
            live?.Id,
            connection?.InstitutionName,
            a.OfficialName,
            a.Classification,
            a.CurrentBalance,
            a.AvailableBalance,
            a.CreditLimit,
            a.BalanceAsOf,
            a.IncludeInNetWorth ? NetWorthCalculator.Contribution(a.Classification, a.CurrentBalance) : 0m,
            a.IncludeInNetWorth,
            a.IncludeInBudget,
            a.IsHidden,
            a.ClosedAt);
    }
}
