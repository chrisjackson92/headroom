using Headroom.Application.Abstractions;
using Headroom.Application.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Headroom.Application.Features.Auth;

/// <summary>
/// Builds <see cref="MeDto"/>. The current user must already be <paramref name="db"/>'s query-filter user, so the
/// budget profile read is scoped to them.
/// </summary>
public sealed class MeReader(IAppDbContext db, IUserAccounts accounts)
{
    /// <summary>Reads the signed-in user.</summary>
    /// <param name="userId">The signed-in user.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The DTO.</returns>
    /// <exception cref="NotFoundException">The user no longer exists.</exception>
    public async Task<MeDto> ReadAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await accounts.FindByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("The account was not found.");
        var wizardCompleted = await db.BudgetProfiles.AsNoTracking()
            .AnyAsync(p => p.UserId == userId && p.WizardCompletedAt != null, cancellationToken);
        return new MeDto(
            user.Id,
            user.Email,
            user.DisplayName,
            user.TimeZone,
            user.IsDemo,
            user.IsAdmin,
            user.EmailConfirmed,
            user.MfaEnabled,
            user.RealLinkingEnabled,
            wizardCompleted);
    }
}
