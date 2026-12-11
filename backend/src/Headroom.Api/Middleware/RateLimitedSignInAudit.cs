// SECURITY-CRITICAL: requires independent review
// CON-001 §6: sign-in attempts rejected by the limiter are still audited. Only the email is read from the body,
// from a bounded prefix; the password is never touched beyond being skipped over.
using System.Buffers;
using System.Text.Json;
using Headroom.Application.Abstractions;
using Headroom.Application.Features.Security;
using Headroom.Domain.Common;

namespace Headroom.Api.Middleware;

/// <summary>Writes the <c>rate_limited</c> audit row.</summary>
internal static partial class RateLimitedSignInAudit
{
    private const int MaxBodyBytes = 4096;

    public static async Task WriteAsync(HttpContext context, CancellationToken cancellationToken)
    {
        var path = context.Request.Path.Value?.TrimEnd('/');
        var isPassword = string.Equals(path, "/api/auth/login", StringComparison.OrdinalIgnoreCase);
        var isMfa = string.Equals(path, "/api/auth/login/mfa", StringComparison.OrdinalIgnoreCase);
        if (!HttpMethods.IsPost(context.Request.Method) || !(isPassword || isMfa))
        {
            return;
        }

        try
        {
            var email = isPassword ? await ReadEmailAsync(context.Request, cancellationToken) : null;
            var services = context.RequestServices;
            services.GetRequiredService<AuditLog>().Failure(
                isPassword ? AuditEventType.LoginAttempt : AuditEventType.MfaChallenge,
                userId: null,
                AuditFailureReason.RateLimited,
                email);
            await services.GetRequiredService<IAppDbContext>().SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // The caller must still get its 429 if the database is unavailable.
            var logger = context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(RateLimitedSignInAudit));
            LogAuditFailed(logger, ex);
        }
    }

    private static async Task<string?> ReadEmailAsync(HttpRequest request, CancellationToken cancellationToken)
    {
        var buffer = ArrayPool<byte>.Shared.Rent(MaxBodyBytes);
        try
        {
            var length = await request.Body.ReadAtLeastAsync(
                buffer.AsMemory(0, MaxBodyBytes), MaxBodyBytes, throwOnEndOfStream: false, cancellationToken);
            using var document = JsonDocument.Parse(buffer.AsMemory(0, length));
            return document.RootElement.ValueKind == JsonValueKind.Object
                ? document.RootElement.EnumerateObject()
                    .Where(p => p.Name.Equals("email", StringComparison.OrdinalIgnoreCase) && p.Value.ValueKind == JsonValueKind.String)
                    .Select(p => p.Value.GetString())
                    .FirstOrDefault()
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer, clearArray: true);
        }
    }

    [LoggerMessage(EventId = 1101, Level = LogLevel.Error, Message = "Could not audit a rate-limited sign-in attempt")]
    private static partial void LogAuditFailed(ILogger logger, Exception exception);
}
