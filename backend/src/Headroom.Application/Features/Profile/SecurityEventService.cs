// SECURITY-CRITICAL: requires independent review
// The user's own audit history (CON-002 §2). Isolation comes from the audit_events query filter: no user ID is
// taken from the request, and the cursor only positions within the caller's rows.
using System.Buffers.Text;
using System.Globalization;
using System.Text;
using System.Text.Json;
using Headroom.Application.Abstractions;
using Headroom.Application.Common;
using Headroom.Application.Exceptions;
using Headroom.Domain.Common;
using Headroom.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Headroom.Application.Features.Profile;

/// <summary>Keyset-paged security events, newest first.</summary>
public sealed class SecurityEventService(IAppDbContext db)
{
    /// <summary>Page size when none is given (CON-001 §8).</summary>
    public const int DefaultLimit = 50;

    /// <summary>Largest page (CON-001 §8).</summary>
    public const int MaxLimit = 200;

    /// <summary>Reads one page.</summary>
    /// <param name="limit">Page size, 1–200.</param>
    /// <param name="cursor">Cursor from the previous page.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The page.</returns>
    /// <exception cref="DomainValidationException">Limit out of range or unreadable cursor.</exception>
    public async Task<Page<SecurityEventDto>> ListAsync(int? limit, string? cursor, CancellationToken cancellationToken)
    {
        var size = limit ?? DefaultLimit;
        if (size is < 1 or > MaxLimit)
        {
            throw DomainValidationException.ForField("limit", $"Use a limit between 1 and {MaxLimit}.");
        }

        var query = db.AuditEvents.AsNoTracking();
        if (!string.IsNullOrEmpty(cursor))
        {
            var (at, id) = Decode(cursor);
            query = query.Where(e => e.CreatedAt < at || (e.CreatedAt == at && e.Id.CompareTo(id) < 0));
        }

        var rows = await query
            .OrderByDescending(e => e.CreatedAt)
            .ThenByDescending(e => e.Id)
            .Take(size + 1)
            .ToListAsync(cancellationToken);

        var items = rows.Take(size).Select(ToDto).ToList();
        var next = rows.Count > size ? Encode(rows[size - 1]) : null;
        return new Page<SecurityEventDto>(items, next);
    }

    private static SecurityEventDto ToDto(AuditEvent e) => new(
        e.Id,
        e.CreatedAt,
        JsonNamingPolicy.CamelCase.ConvertName(e.EventType.ToString()),
        e.Outcome switch
        {
            AuditOutcome.Success => SecurityEventOutcome.Success,
            AuditOutcome.Failure => SecurityEventOutcome.Failure,
            _ => null,
        },
        e.IpAddress?.ToString(),
        e.UserAgent);

    private static string Encode(AuditEvent last) => Base64Url.EncodeToString(Encoding.ASCII.GetBytes(
        string.Create(CultureInfo.InvariantCulture, $"{last.CreatedAt.UtcTicks}:{last.Id:N}")));

    private static (DateTimeOffset At, Guid Id) Decode(string cursor)
    {
        if (cursor.Length <= 128 && Base64Url.IsValid(cursor))
        {
            var parts = Encoding.ASCII.GetString(Base64Url.DecodeFromChars(cursor)).Split(':');
            if (parts.Length == 2
                && long.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var ticks)
                && ticks <= DateTimeOffset.MaxValue.UtcTicks
                && Guid.TryParseExact(parts[1], "N", out var id))
            {
                return (new DateTimeOffset(ticks, TimeSpan.Zero), id);
            }
        }

        throw DomainValidationException.ForField("cursor", "The cursor is not valid.");
    }
}
