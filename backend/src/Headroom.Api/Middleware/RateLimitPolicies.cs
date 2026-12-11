// CON-001 §6 rate limits. Partitions use the client IP after ForwardedHeaders (trusted proxies only), so a
// spoofed X-Forwarded-For cannot pick its own partition.
using System.Globalization;
using System.Security.Claims;
using System.Threading.RateLimiting;
using Headroom.Api.Errors;
using Headroom.Application.Exceptions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Headroom.Api.Middleware;

/// <summary>Named rate-limiter policies.</summary>
internal static class RateLimitPolicies
{
    /// <summary>Auth routes: 10/min per IP, fixed window.</summary>
    public const string Auth = "auth";

    /// <summary>Demo sign-in: 10/min per IP.</summary>
    public const string Demo = "demo";

    /// <summary>Manual sync: 6/hour per user.</summary>
    public const string Sync = "sync";

    /// <summary>Everything else authenticated: 120/min per user, sliding window.</summary>
    public const string Standard = "standard";

    private const int AuthPerMinute = 10;
    private const int SyncPerHour = 6;
    private const int StandardPerMinute = 120;
    private const int SlidingSegments = 6;

    private static readonly TimeSpan StandardWindow = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan StandardSegment = StandardWindow / SlidingSegments;

    public static IServiceCollection AddHeadroomRateLimiting(this IServiceCollection services)
    {
        services.AddRateLimiter(o =>
        {
            o.AddPolicy(Auth, ctx => FixedWindow(ClientIp(ctx), AuthPerMinute, TimeSpan.FromMinutes(1)));
            o.AddPolicy(Demo, ctx => FixedWindow(ClientIp(ctx), AuthPerMinute, TimeSpan.FromMinutes(1)));
            o.AddPolicy(Sync, ctx => FixedWindow(UserOrIp(ctx), SyncPerHour, TimeSpan.FromHours(1)));
            o.AddPolicy(Standard, ctx => RateLimitPartition.GetSlidingWindowLimiter(
                UserOrIp(ctx),
                _ => new SlidingWindowRateLimiterOptions
                {
                    PermitLimit = StandardPerMinute,
                    Window = StandardWindow,
                    SegmentsPerWindow = SlidingSegments,
                    QueueLimit = 0,
                }));
            o.OnRejected = OnRejectedAsync;
        });
        return services;
    }

    private static RateLimitPartition<string> FixedWindow(string key, int permits, TimeSpan window) =>
        RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permits,
            Window = window,
            QueueLimit = 0,
        });

    private static string ClientIp(HttpContext context) =>
        "ip:" + (context.Connection.RemoteIpAddress?.ToString() ?? "unknown");

    private static string UserOrIp(HttpContext context) =>
        context.User.FindFirstValue(ClaimTypes.NameIdentifier) is { } userId ? "user:" + userId : ClientIp(context);

    // 429 Problem with code rate_limited and Retry-After in seconds (CON-001 §6).
    private static async ValueTask OnRejectedAsync(OnRejectedContext context, CancellationToken cancellationToken)
    {
        var http = context.HttpContext;
        // Fixed-window leases report RetryAfter; sliding-window leases do not, so "standard" falls back to the
        // length of one window segment (the earliest moment permits can be released).
        var retryAfter = context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var reported)
            ? reported
            : StandardSegment;
        http.Response.Headers.RetryAfter =
            Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);

        await RateLimitedSignInAudit.WriteAsync(http, cancellationToken);

        http.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status429TooManyRequests,
            Detail = "Too many requests. Retry after the indicated delay.",
            Extensions = { [ProblemDetailsSetup.CodeKey] = ErrorCodes.RateLimited },
        };
        var problems = http.RequestServices.GetRequiredService<IProblemDetailsService>();
        await problems.WriteAsync(new ProblemDetailsContext { HttpContext = http, ProblemDetails = problem });
    }
}
