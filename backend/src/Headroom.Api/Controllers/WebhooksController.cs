// SECURITY-CRITICAL: requires independent review
// Inbound provider webhooks (CON-002 §12). Anonymous and exempt from antiforgery and rate limiting: the
// signature is the authentication (CON-001 §2.2, §6). The body is read raw because the JWT signs its hash.
using Headroom.Api.Http;
using Headroom.Application.Features.Connections;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Headroom.Api.Controllers;

/// <summary>Webhook routes.</summary>
[ApiController]
[Route("api/webhooks")]
[Tags("Webhooks")]
public sealed class WebhooksController(WebhookService webhooks) : ControllerBase
{
    /// <summary>Receives a Plaid webhook; the raw body is hashed against the Plaid-Verification JWT, so no request schema is declared.</summary>
    /// <param name="verification">The <c>Plaid-Verification</c> JWT.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The documented response.</returns>
    [HttpPost("plaid", Name = "webhooksPlaid")]
    [AllowAnonymous] // REF: CON-002 §12 (anon + Plaid-Verification JWT)
    [DisableRateLimiting] // REF: CON-001 §6 (webhooks: no rate limit; signature-verified, idempotent)
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProblemResponse(StatusCodes.Status400BadRequest)]
    [ProblemResponse(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Plaid(
        [FromHeader(Name = "Plaid-Verification")] string? verification, CancellationToken cancellationToken)
    {
        var body = await ReadBodyAsync(cancellationToken);
        await webhooks.ReceiveAsync(verification, body, cancellationToken);
        return Ok();
    }

    private async Task<byte[]> ReadBodyAsync(CancellationToken cancellationToken)
    {
        // Read at most one byte past the limit, so an oversized body is refused without buffering all of it.
        using var buffer = new MemoryStream();
        var limit = WebhookService.MaxBodyBytes + 1;
        var chunk = new byte[4096];
        int read;
        while (buffer.Length < limit && (read = await Request.Body.ReadAsync(chunk.AsMemory(0, (int)Math.Min(chunk.Length, limit - buffer.Length)), cancellationToken)) > 0)
        {
            await buffer.WriteAsync(chunk.AsMemory(0, read), cancellationToken);
        }

        return buffer.ToArray();
    }
}
