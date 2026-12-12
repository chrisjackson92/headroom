// SECURITY-CRITICAL: requires independent review (anonymous endpoint; the signature is the only authentication)
// Plaid webhooks (CON-002 §12, BLU-003 §5). Reading guide:
//   ReceiveAsync (request time): verify -> parse -> store once -> hand to the worker. Nothing is stored for an
//     unverified request. The stored payload is a small allowlisted subset, never the raw body.
//   WebhookProcessor (worker time): runs with the connection's owner as the current user, so the normal per-user
//     filter applies. Processing is idempotent: a status change to the same state, or a sync, can run twice.
// Dedupe key = body hash + JWT iat: a redelivery of the same message is dropped, while a later webhook with an
// identical body (Plaid repeats SYNC_UPDATES_AVAILABLE) still counts.
using System.Globalization;
using System.Text.Json;
using Headroom.Application.Abstractions;
using Headroom.Application.Common;
using Headroom.Application.Exceptions;
using Headroom.Domain.Common;
using Headroom.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Headroom.Application.Features.Connections;

/// <summary>Receives provider webhooks.</summary>
public sealed partial class WebhookService(
    IAppDbContext db,
    IWebhookVerifier verifier,
    IConnectionDirectory directory,
    ISyncDispatcher dispatcher,
    TimeProvider time,
    ILogger<WebhookService> logger)
{
    /// <summary>The provider name stored in <c>webhook_events.provider</c>.</summary>
    public const string ProviderName = "plaid";

    /// <summary>Largest body accepted (Plaid's are a few hundred bytes).</summary>
    public const int MaxBodyBytes = 64 * 1024;

    /// <summary>Verifies, records and queues a Plaid webhook.</summary>
    /// <param name="verificationToken">The <c>Plaid-Verification</c> header.</param>
    /// <param name="body">The raw body.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task; completion means "200".</returns>
    /// <exception cref="UnauthenticatedException">The signature is missing, wrong, stale or for another body.</exception>
    /// <exception cref="BadRequestException">The body is not a Plaid webhook.</exception>
    public async Task ReceiveAsync(string? verificationToken, ReadOnlyMemory<byte> body, CancellationToken cancellationToken)
    {
        if (body.Length > MaxBodyBytes)
        {
            throw new BadRequestException("The request body is too large.");
        }

        var verified = await verifier.VerifyAsync(verificationToken, body, cancellationToken)
            ?? throw new UnauthenticatedException("The webhook signature could not be verified.");
        var message = Parse(body);

        var now = time.GetUtcNow();
        var entry = new WebhookEvent
        {
            Id = Guid.CreateVersion7(),
            Provider = ProviderName,
            DedupeKey = $"{verified.BodySha256}:{verified.IssuedAt.ToString(CultureInfo.InvariantCulture)}",
            ReceivedAt = now,
            Status = WebhookEventStatus.Received,
            Payload = message.SanitizedJson,
        };
        db.WebhookEvents.Add(entry);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (DbErrors.IsUniqueViolation(ex))
        {
            db.WebhookEvents.Remove(entry);
            return; // a redelivery: already recorded, processed once
        }

        var owner = await directory.FindByItemAsync(ProviderCode.Plaid, message.ItemId, cancellationToken);
        if (owner is null)
        {
            LogUnknownItem(logger, message.Type, message.Code);
            entry.Status = WebhookEventStatus.Processed;
            entry.ProcessedAt = now;
            await db.SaveChangesAsync(cancellationToken);
            return;
        }

        dispatcher.TryEnqueueWebhook(owner.UserId, entry.Id);
    }

    private static PlaidMessage Parse(ReadOnlyMemory<byte> body)
    {
        try
        {
            using var document = JsonDocument.Parse(body);
            var root = document.RootElement;
            var type = Text(root, "webhook_type");
            var code = Text(root, "webhook_code");
            var item = Text(root, "item_id");
            if (root.ValueKind != JsonValueKind.Object || type is null || code is null || item is null)
            {
                throw new BadRequestException("The request body is not a valid webhook.");
            }

            var errorCode = root.TryGetProperty("error", out var error) && error.ValueKind == JsonValueKind.Object
                ? Text(error, "error_code")
                : null;
            var consent = Text(root, "consent_expiration_time");
            var sanitized = JsonSerializer.Serialize(new Dictionary<string, string?>
            {
                ["webhook_type"] = Clip(type),
                ["webhook_code"] = Clip(code),
                ["item_id"] = Clip(item),
                ["environment"] = Clip(Text(root, "environment")),
                ["error_code"] = Clip(errorCode),
                ["consent_expiration_time"] = Clip(consent),
            }.Where(kv => kv.Value is not null).ToDictionary());
            return new PlaidMessage(Clip(type)!, Clip(code)!, Clip(item)!, sanitized);
        }
        catch (JsonException)
        {
            throw new BadRequestException("The request body is not valid JSON.");
        }
    }

    private static string? Text(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static string? Clip(string? value) => value is { Length: > 128 } ? value[..128] : value;

    [LoggerMessage(EventId = 5401, Level = LogLevel.Information, Message = "Webhook {WebhookType}:{WebhookCode} is for an item we do not know; ignored")]
    private static partial void LogUnknownItem(ILogger logger, string webhookType, string webhookCode);

    private sealed record PlaidMessage(string Type, string Code, string ItemId, string SanitizedJson);
}

/// <summary>Applies a stored webhook for its owner. Runs in the worker with the owner as the current user.</summary>
public sealed partial class WebhookProcessor(
    IAppDbContext db,
    ConnectionSyncService sync,
    TimeProvider time,
    ILogger<WebhookProcessor> logger)
{
    private const string SyncUpdates = "TRANSACTIONS:SYNC_UPDATES_AVAILABLE";
    private const string ItemError = "ITEM:ERROR";
    private const string PendingExpiration = "ITEM:PENDING_EXPIRATION";
    private const string PermissionRevoked = "ITEM:USER_PERMISSION_REVOKED";
    private const string HoldingsUpdate = "HOLDINGS:DEFAULT_UPDATE";
    private const string LoginRequired = "ITEM_LOGIN_REQUIRED";

    /// <summary>Processes one stored event, once.</summary>
    /// <param name="eventId">The <c>webhook_events</c> row.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task.</returns>
    public async Task ProcessAsync(Guid eventId, CancellationToken cancellationToken)
    {
        var entry = await db.WebhookEvents.FirstOrDefaultAsync(e => e.Id == eventId, cancellationToken);
        if (entry is not { Status: WebhookEventStatus.Received })
        {
            return;
        }

        try
        {
            using var payload = JsonDocument.Parse(entry.Payload);
            await ApplyAsync(payload.RootElement, cancellationToken);
            entry.Status = WebhookEventStatus.Processed;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            entry.Status = WebhookEventStatus.Failed;
            LogFailed(logger, ex, eventId);
        }

        entry.ProcessedAt = time.GetUtcNow();
        await db.SaveChangesAsync(CancellationToken.None);
    }

    private async Task ApplyAsync(JsonElement payload, CancellationToken cancellationToken)
    {
        var type = Read(payload, "webhook_type");
        var code = Read(payload, "webhook_code");
        var itemId = Read(payload, "item_id");
        var connection = await db.Connections.FirstOrDefaultAsync(
            c => c.Provider == ProviderCode.Plaid && c.ExternalItemId == itemId && c.Status != ConnectionStatus.Disconnected,
            cancellationToken);
        if (connection is null)
        {
            return;
        }

        switch ($"{type}:{code}")
        {
            case SyncUpdates:
                await sync.SyncAsync(connection.Id, cancellationToken);
                return;
            case ItemError:
                Mark(connection, Read(payload, "error_code"));
                break;
            case PermissionRevoked:
                Mark(connection, "USER_PERMISSION_REVOKED");
                break;
            case PendingExpiration:
                connection.ConsentExpiresAt = DateTimeOffset.TryParse(
                    Read(payload, "consent_expiration_time"), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var at)
                    ? at
                    : connection.ConsentExpiresAt;
                break;
            case HoldingsUpdate:
                return; // no holdings table in the MVP (BLU-002); acknowledged
            default:
                return; // recorded and ignored (CON-002 §12)
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private static void Mark(Connection connection, string? errorCode)
    {
        var detail = SafeCode(errorCode);
        connection.Status = detail is LoginRequired or "USER_PERMISSION_REVOKED" or "ITEM_LOCKED"
            ? ConnectionStatus.ReauthRequired
            : ConnectionStatus.Error;
        connection.StatusDetail = detail;
    }

    private static string? SafeCode(string? code) =>
        code is { Length: > 0 and <= 64 } && code.All(c => c is (>= 'A' and <= 'Z') or '_') ? code : null;

    private static string? Read(JsonElement payload, string name) =>
        payload.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    [LoggerMessage(EventId = 5402, Level = LogLevel.Error, Message = "Processing webhook event {EventId} failed")]
    private static partial void LogFailed(ILogger logger, Exception exception, Guid eventId);
}
