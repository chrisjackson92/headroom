// SECURITY-CRITICAL: requires independent review
// Provider connections (CON-002 §3). Every rule lives in ConnectionService; this class only binds and maps.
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
public sealed class ConnectionsController(ConnectionService connections) : ControllerBase
{
    /// <summary>Lists the user's connections with their accounts.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The documented response.</returns>
    [HttpGet(Name = "connectionsList")]
    [ProducesResponseType<IReadOnlyList<ConnectionDto>>(StatusCodes.Status200OK, "application/json")]
    [ProblemResponse(StatusCodes.Status401Unauthorized)]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> List(CancellationToken cancellationToken) =>
        Ok(await connections.ListAsync(cancellationToken));

    /// <summary>Creates a Plaid Link token (<c>production</c> additionally needs real linking, enforced in the service).</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <param name="request">Provider, environment and, for re-authentication, the connection.</param>
    /// <returns>The documented response.</returns>
    [HttpPost("link-token", Name = "connectionsLinkToken")]
    [ProducesResponseType<LinkTokenDto>(StatusCodes.Status200OK, "application/json")]
    [ProblemResponse(StatusCodes.Status401Unauthorized)]
    [ProblemResponse(StatusCodes.Status403Forbidden)]
    [ProblemResponse(StatusCodes.Status422UnprocessableEntity)]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> LinkToken(LinkTokenRequest request, CancellationToken cancellationToken) =>
        Ok(await connections.CreateLinkTokenAsync(request, cancellationToken));

    /// <summary>Exchanges a Link public token for a connection. Replays of the same key return the original answer.</summary>
    /// <param name="idempotencyKey">UUID that identifies this attempt (CON-001 §8).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <param name="request">Public token and institution.</param>
    /// <returns>The documented response.</returns>
    [HttpPost("exchange", Name = "connectionsExchange")]
    [ProducesResponseType<ConnectionDto>(StatusCodes.Status201Created, "application/json")]
    [ProblemResponse(StatusCodes.Status401Unauthorized)]
    [ProblemResponse(StatusCodes.Status403Forbidden)]
    [ProblemResponse(StatusCodes.Status409Conflict)]
    [ProblemResponse(StatusCodes.Status422UnprocessableEntity)]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    [ProblemResponse(StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> Exchange(
        [FromHeader(Name = "Idempotency-Key"), Required] Guid idempotencyKey,
        ExchangeRequest request,
        CancellationToken cancellationToken) =>
        StatusCode(StatusCodes.Status201Created, await connections.ExchangeAsync(idempotencyKey, request, cancellationToken));

    /// <summary>Queues a sync of one connection (6 per hour per user).</summary>
    /// <param name="id">Connection ID.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The documented response.</returns>
    [HttpPost("{id:guid}/sync", Name = "connectionsSync")]
    [EnableRateLimiting(RateLimitPolicies.Sync)]
    [ProducesResponseType<AcceptedDto>(StatusCodes.Status202Accepted, "application/json")]
    [ProblemResponse(StatusCodes.Status401Unauthorized)]
    [ProblemResponse(StatusCodes.Status404NotFound)]
    [ProblemResponse(StatusCodes.Status409Conflict)]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Sync(Guid id, CancellationToken cancellationToken)
    {
        await connections.QueueSyncAsync(id, cancellationToken);
        return Accepted(new AcceptedDto("Sync queued."));
    }

    /// <summary>Marks a connection active after Link update mode succeeded and queues a sync.</summary>
    /// <param name="id">Connection ID.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The documented response.</returns>
    [HttpPost("{id:guid}/reconnected", Name = "connectionsReconnected")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProblemResponse(StatusCodes.Status401Unauthorized)]
    [ProblemResponse(StatusCodes.Status404NotFound)]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Reconnected(Guid id, CancellationToken cancellationToken)
    {
        await connections.MarkReconnectedAsync(id, cancellationToken);
        return NoContent();
    }

    /// <summary>Removes a connection, revoking it at the provider.</summary>
    /// <param name="id">Connection ID.</param>
    /// <param name="mode">Keep or delete the connection's data; default <c>keepHistory</c>.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The documented response.</returns>
    [HttpDelete("{id:guid}", Name = "connectionsDelete")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProblemResponse(StatusCodes.Status401Unauthorized)]
    [ProblemResponse(StatusCodes.Status404NotFound)]
    [ProblemResponse(StatusCodes.Status422UnprocessableEntity)]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Delete(
        Guid id, CancellationToken cancellationToken, [FromQuery] DisconnectMode mode = DisconnectMode.KeepHistory)
    {
        await connections.DisconnectAsync(id, mode, cancellationToken);
        return NoContent();
    }
}
