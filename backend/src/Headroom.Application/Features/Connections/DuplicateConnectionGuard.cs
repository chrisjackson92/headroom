// Duplicate-Item guard (BLU-003 §5, CON-002 §3, RES-001 §1). Two layers, because a second Item at the same
// institution burns a Plaid plan slot:
//   1. EnsureNotLinkedAsync runs BEFORE the token exchange, so nothing is created at the provider.
//   2. IsDuplicateViolation recognizes the unique indexes ux_connections_user_institution / ux_connections_item
//      when two requests race past layer 1; the caller must then revoke the Item it just created.
using Headroom.Application.Abstractions;
using Headroom.Application.Common;
using Headroom.Application.Exceptions;
using Headroom.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Headroom.Application.Features.Connections;

/// <summary>Rejects a second active connection to the same institution.</summary>
public sealed class DuplicateConnectionGuard(IAppDbContext db)
{
    /// <summary>The unique index per user and institution (BLU-002 §3.4).</summary>
    public const string UserInstitutionIndex = "ux_connections_user_institution";

    /// <summary>The unique index per provider item (BLU-002 §3.4).</summary>
    public const string ItemIndex = "ux_connections_item";

    /// <summary>Throws <c>409 duplicate_connection</c> if the user already has a live connection to the institution.</summary>
    /// <param name="provider">Provider.</param>
    /// <param name="environment">Environment.</param>
    /// <param name="institutionId">Institution ID.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task.</returns>
    /// <exception cref="ConflictException"><c>duplicate_connection</c>.</exception>
    public async Task EnsureNotLinkedAsync(
        ProviderCode provider, ProviderEnvironment environment, string institutionId, CancellationToken cancellationToken)
    {
        var linked = await db.Connections.AsNoTracking().AnyAsync(
            c => c.Provider == provider
                && c.Environment == environment
                && c.InstitutionId == institutionId
                && c.Status != ConnectionStatus.Disconnected,
            cancellationToken);
        if (linked)
        {
            throw Duplicate();
        }
    }

    /// <summary>Whether a save failed because of one of the duplicate-Item unique indexes.</summary>
    /// <param name="exception">The save exception.</param>
    /// <returns><c>true</c> for a duplicate connection or item.</returns>
    public static bool IsDuplicateViolation(DbUpdateException exception) =>
        DbErrors.IsUniqueViolation(exception, UserInstitutionIndex) || DbErrors.IsUniqueViolation(exception, ItemIndex);

    /// <summary>The exception to return for a duplicate.</summary>
    /// <returns>The <c>duplicate_connection</c> conflict.</returns>
    public static ConflictException Duplicate() =>
        new("This institution is already connected.", ErrorCodes.DuplicateConnection);
}
