// SECURITY-CRITICAL: requires independent review
// CON-002 §2: DELETE /api/me. A separate controller from MeController so each has one responsibility; the route and
// the OpenAPI tag are the same.
using Headroom.Api.Auth;
using Headroom.Api.Http;
using Headroom.Application.Features.Profile;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Headroom.Api.Controllers;

/// <summary>Account deletion.</summary>
[ApiController]
[Route("api/me")]
[Tags("Me")]
public sealed class AccountDeletionController(AccountDeletionService deletion) : ControllerBase
{
    /// <summary>Deletes the account and all its data after revoking provider connections.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <param name="request">Password, and the authenticator code when MFA is enabled.</param>
    /// <returns>The documented response.</returns>
    [HttpDelete(Name = "meDelete")]
    [Authorize(Policy = AuthPolicies.NotDemo)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProblemResponse(StatusCodes.Status401Unauthorized)]
    [ProblemResponse(StatusCodes.Status403Forbidden)]
    [ProblemResponse(StatusCodes.Status422UnprocessableEntity)]
    [ProblemResponse(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Delete(DeleteAccountRequest request, CancellationToken cancellationToken)
    {
        await deletion.DeleteAsync(request, cancellationToken);
        return NoContent();
    }
}
