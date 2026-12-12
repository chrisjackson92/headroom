// Accounts (CON-002 §4). Contract stubs: every action answers 501 until its task lands
// (EVO-002 item 3, SPR-003-BE T-041).
using Headroom.Api.Http;
using Headroom.Application.Features.Accounts;
using Microsoft.AspNetCore.Mvc;

namespace Headroom.Api.Controllers;

/// <summary>Account routes.</summary>
[ApiController]
[Route("api/accounts")]
[Tags("Accounts")]
public sealed class AccountsController : ControllerBase
{
    /// <summary>Lists the user's accounts.</summary>
    /// <param name="includeHidden">Include hidden accounts; default <c>false</c>.</param>
    /// <returns>501 until implemented.</returns>
    [HttpGet(Name = "accountsList")]
    [ProducesResponseType<IReadOnlyList<AccountDto>>(StatusCodes.Status200OK, "application/json")]
    [ProblemResponse(StatusCodes.Status401Unauthorized)]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public IActionResult List([FromQuery] bool includeHidden = false) => this.NotImplementedStub();

    /// <summary>Gets one account.</summary>
    /// <param name="id">Account ID.</param>
    /// <returns>501 until implemented.</returns>
    [HttpGet("{id:guid}", Name = "accountsGet")]
    [ProducesResponseType<AccountDto>(StatusCodes.Status200OK, "application/json")]
    [ProblemResponse(StatusCodes.Status401Unauthorized)]
    [ProblemResponse(StatusCodes.Status404NotFound)]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public IActionResult Get(Guid id) => this.NotImplementedStub();

    /// <summary>Renames an account or changes its net worth, budget and visibility flags.</summary>
    /// <param name="id">Account ID.</param>
    /// <param name="request">Fields to change.</param>
    /// <returns>501 until implemented.</returns>
    [HttpPatch("{id:guid}", Name = "accountsUpdate")]
    [ProducesResponseType<AccountDto>(StatusCodes.Status200OK, "application/json")]
    [ProblemResponse(StatusCodes.Status401Unauthorized)]
    [ProblemResponse(StatusCodes.Status404NotFound)]
    [ProblemResponse(StatusCodes.Status422UnprocessableEntity)]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public IActionResult Update(Guid id, UpdateAccountRequest request) => this.NotImplementedStub();
}
