// Net worth (CON-002 §4). Contract stubs: every action answers 501 until its task lands
// (EVO-002 item 3, SPR-003-BE T-041).
using Headroom.Api.Http;
using Headroom.Application.Features.Accounts;
using Microsoft.AspNetCore.Mvc;

namespace Headroom.Api.Controllers;

/// <summary>Net worth routes.</summary>
[ApiController]
[Route("api/net-worth")]
[Tags("Accounts")]
public sealed class NetWorthController : ControllerBase
{
    /// <summary>Net worth right now.</summary>
    /// <returns>501 until implemented.</returns>
    [HttpGet(Name = "netWorthGet")]
    [ProducesResponseType<NetWorthDto>(StatusCodes.Status200OK, "application/json")]
    [ProblemResponse(StatusCodes.Status401Unauthorized)]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public IActionResult Get() => this.NotImplementedStub();

    /// <summary>Net worth over time, at most five years.</summary>
    /// <param name="from">First date, inclusive.</param>
    /// <param name="to">Last date, inclusive.</param>
    /// <param name="interval">Bucket size: <c>day</c>, <c>week</c> or <c>month</c>.</param>
    /// <returns>501 until implemented.</returns>
    [HttpGet("history", Name = "netWorthHistory")]
    [ProducesResponseType<IReadOnlyList<NetWorthPointDto>>(StatusCodes.Status200OK, "application/json")]
    [ProblemResponse(StatusCodes.Status401Unauthorized)]
    [ProblemResponse(StatusCodes.Status422UnprocessableEntity)]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public IActionResult History([FromQuery] DateOnly? from, [FromQuery] DateOnly? to, [FromQuery] NetWorthInterval? interval) =>
        this.NotImplementedStub();
}
