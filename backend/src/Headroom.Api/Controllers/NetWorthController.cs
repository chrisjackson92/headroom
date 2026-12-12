// Net worth (CON-002 §4).
using Headroom.Api.Http;
using Headroom.Application.Features.Accounts;
using Microsoft.AspNetCore.Mvc;

namespace Headroom.Api.Controllers;

/// <summary>Net worth routes.</summary>
[ApiController]
[Route("api/net-worth")]
[Tags("Accounts")]
public sealed class NetWorthController(NetWorthService netWorth) : ControllerBase
{
    /// <summary>Net worth right now.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The documented response.</returns>
    [HttpGet(Name = "netWorthGet")]
    [ProducesResponseType<NetWorthDto>(StatusCodes.Status200OK, "application/json")]
    [ProblemResponse(StatusCodes.Status401Unauthorized)]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken) =>
        Ok(await netWorth.GetAsync(cancellationToken));

    /// <summary>Net worth over time, at most five years.</summary>
    /// <param name="from">First date, inclusive.</param>
    /// <param name="to">Last date, inclusive.</param>
    /// <param name="interval">Bucket size: <c>day</c>, <c>week</c> or <c>month</c>.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The documented response.</returns>
    [HttpGet("history", Name = "netWorthHistory")]
    [ProducesResponseType<IReadOnlyList<NetWorthPointDto>>(StatusCodes.Status200OK, "application/json")]
    [ProblemResponse(StatusCodes.Status401Unauthorized)]
    [ProblemResponse(StatusCodes.Status422UnprocessableEntity)]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> History(
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        [FromQuery] NetWorthInterval? interval,
        CancellationToken cancellationToken) =>
        Ok(await netWorth.HistoryAsync(from, to, interval, cancellationToken));
}
