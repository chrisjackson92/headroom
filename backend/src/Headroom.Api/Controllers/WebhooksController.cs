// SECURITY-CRITICAL: requires independent review
// Inbound provider webhooks (CON-002 §12). Anonymous and exempt from antiforgery and rate limiting: the
// signature is the authentication (CON-001 §2.2, §6). Contract stub until SPR-003-BE T-040.
using Headroom.Api.Http;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Headroom.Api.Controllers;

/// <summary>Webhook routes.</summary>
[ApiController]
[Route("api/webhooks")]
[Tags("Webhooks")]
public sealed class WebhooksController : ControllerBase
{
    /// <summary>Receives a Plaid webhook; the raw body is hashed against the Plaid-Verification JWT, so no request schema is declared.</summary>
    /// <returns>501 until implemented.</returns>
    [HttpPost("plaid", Name = "webhooksPlaid")]
    [AllowAnonymous] // REF: CON-002 §12 (anon + Plaid-Verification JWT)
    [DisableRateLimiting] // REF: CON-001 §6 (webhooks: no rate limit; signature-verified, idempotent)
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProblemResponse(StatusCodes.Status400BadRequest)]
    [ProblemResponse(StatusCodes.Status401Unauthorized)]
    public IActionResult Plaid() => this.NotImplementedStub();
}
