// SECURITY-CRITICAL: requires independent review
// Provider connections (CON-002 §3). Contract stubs: every action answers 501 until its task lands
// (EVO-002 item 3, SPR-003-BE T-038).
using System.ComponentModel.DataAnnotations;
using Headroom.Api.Http;
using Headroom.Api.Middleware;
using Headroom.Application.Features.Auth;
using Headroom.Application.Features.Connections;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Headroom.Api.Controllers;

/// <summary>Connection routes.</summary>
[ApiController]
[Route("api/connections")]
[Tags("Connections")]
public sealed class ConnectionsController : ControllerBase
{
    /// <summary>Lists the user's connections with their accounts.</summary>
    /// <returns>501 until implemented.</returns>
    [HttpGet(Name = "connectionsList")]
    [ProducesResponseType<IReadOnlyList<ConnectionDto>>(StatusCodes.Status200OK, "application/json")]
    [ProblemResponse(StatusCodes.Status401Unauthorized)]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public IActionResult List() => this.NotImplementedStub();

    /// <summary>Creates a Plaid Link token (<c>production</c> additionally needs real linking, enforced in the service).</summary>
    /// <param name="request">Provider, environment and, for re-authentication, the connection.</param>
    /// <returns>501 until implemented.</returns>
    [HttpPost("link-token", Name = "connectionsLinkToken")]
    [ProducesResponseType<LinkTokenDto>(StatusCodes.Status200OK, "application/json")]
    [ProblemResponse(StatusCodes.Status401Unauthorized)]
    [ProblemResponse(StatusCodes.Status403Forbidden)]
    [ProblemResponse(StatusCodes.Status422UnprocessableEntity)]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public IActionResult LinkToken(LinkTokenRequest request) => this.NotImplementedStub();

    /// <summary>Exchanges a Link public token for a connection. Replays of the same key return the original answer.</summary>
    /// <param name="idempotencyKey">UUID that identifies this attempt (CON-001 §8).</param>
    /// <param name="request">Public token and institution.</param>
    /// <returns>501 until implemented.</returns>
    [HttpPost("exchange", Name = "connectionsExchange")]
    [ProducesResponseType<ConnectionDto>(StatusCodes.Status201Created, "application/json")]
    [ProblemResponse(StatusCodes.Status401Unauthorized)]
    [ProblemResponse(StatusCodes.Status403Forbidden)]
    [ProblemResponse(StatusCodes.Status409Conflict)]
    [ProblemResponse(StatusCodes.Status422UnprocessableEntity)]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    [ProblemResponse(StatusCodes.Status502BadGateway)]
    public IActionResult Exchange([FromHeader(Name = "Idempotency-Key"), Required] Guid idempotencyKey, ExchangeRequest request) =>
        this.NotImplementedStub();

    /// <summary>Queues a sync of one connection (6 per hour per user).</summary>
    /// <param name="id">Connection ID.</param>
    /// <returns>501 until implemented.</returns>
    [HttpPost("{id:guid}/sync", Name = "connectionsSync")]
    [EnableRateLimiting(RateLimitPolicies.Sync)]
    [ProducesResponseType<AcceptedDto>(StatusCodes.Status202Accepted, "application/json")]
    [ProblemResponse(StatusCodes.Status401Unauthorized)]
    [ProblemResponse(StatusCodes.Status404NotFound)]
    [ProblemResponse(StatusCodes.Status409Conflict)]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public IActionResult Sync(Guid id) => this.NotImplementedStub();

    /// <summary>Marks a connection active after Link update mode succeeded and queues a sync.</summary>
    /// <param name="id">Connection ID.</param>
    /// <returns>501 until implemented.</returns>
    [HttpPost("{id:guid}/reconnected", Name = "connectionsReconnected")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProblemResponse(StatusCodes.Status401Unauthorized)]
    [ProblemResponse(StatusCodes.Status404NotFound)]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public IActionResult Reconnected(Guid id) => this.NotImplementedStub();

    /// <summary>Removes a connection, revoking it at the provider.</summary>
    /// <param name="id">Connection ID.</param>
    /// <param name="mode">Keep or delete the connection's data; default <c>keepHistory</c>.</param>
    /// <returns>501 until implemented.</returns>
    [HttpDelete("{id:guid}", Name = "connectionsDelete")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProblemResponse(StatusCodes.Status401Unauthorized)]
    [ProblemResponse(StatusCodes.Status404NotFound)]
    [ProblemResponse(StatusCodes.Status422UnprocessableEntity)]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public IActionResult Delete(Guid id, [FromQuery] DisconnectMode mode = DisconnectMode.KeepHistory) =>
        this.NotImplementedStub();
}
