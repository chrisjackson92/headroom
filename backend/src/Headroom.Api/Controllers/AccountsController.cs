// Accounts (CON-002 §4).
using Headroom.Api.Http;
using Headroom.Application.Features.Accounts;
using Microsoft.AspNetCore.Mvc;

namespace Headroom.Api.Controllers;

/// <summary>Account routes.</summary>
[ApiController]
[Route("api/accounts")]
[Tags("Accounts")]
public sealed class AccountsController(AccountService accounts) : ControllerBase
{
    /// <summary>Lists the user's accounts.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <param name="includeHidden">Include hidden accounts; default <c>false</c>.</param>
    /// <returns>The documented response.</returns>
    [HttpGet(Name = "accountsList")]
    [ProducesResponseType<IReadOnlyList<AccountDto>>(StatusCodes.Status200OK, "application/json")]
    [ProblemResponse(StatusCodes.Status401Unauthorized)]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> List(CancellationToken cancellationToken, [FromQuery] bool includeHidden = false) =>
        Ok(await accounts.ListAsync(includeHidden, cancellationToken));

    /// <summary>Gets one account.</summary>
    /// <param name="id">Account ID.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The documented response.</returns>
    [HttpGet("{id:guid}", Name = "accountsGet")]
    [ProducesResponseType<AccountDto>(StatusCodes.Status200OK, "application/json")]
    [ProblemResponse(StatusCodes.Status401Unauthorized)]
    [ProblemResponse(StatusCodes.Status404NotFound)]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken) =>
        Ok(await accounts.GetAsync(id, cancellationToken));

    /// <summary>Renames an account or changes its net worth, budget and visibility flags.</summary>
    /// <param name="id">Account ID.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <param name="request">Fields to change.</param>
    /// <returns>The documented response.</returns>
    [HttpPatch("{id:guid}", Name = "accountsUpdate")]
    [ProducesResponseType<AccountDto>(StatusCodes.Status200OK, "application/json")]
    [ProblemResponse(StatusCodes.Status401Unauthorized)]
    [ProblemResponse(StatusCodes.Status404NotFound)]
    [ProblemResponse(StatusCodes.Status422UnprocessableEntity)]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Update(Guid id, UpdateAccountRequest request, CancellationToken cancellationToken) =>
        Ok(await accounts.UpdateAsync(id, request, cancellationToken));
}
