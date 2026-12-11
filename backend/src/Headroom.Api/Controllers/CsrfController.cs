// SECURITY-CRITICAL: requires independent review
// CON-001 §2.2: hands the browser its antiforgery token.
using Headroom.Api.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Headroom.Api.Controllers;

/// <summary>Antiforgery token route.</summary>
[ApiController]
[Route("api/auth")]
[Tags("Auth")]
public sealed class CsrfController(XsrfCookie xsrf) : ControllerBase
{
    /// <summary>Issues the <c>XSRF-TOKEN</c> cookie.</summary>
    /// <returns>No content.</returns>
    [HttpGet("csrf", Name = "authCsrf")]
    [AllowAnonymous] // REF: CON-002 §1 (anon)
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public IActionResult Csrf()
    {
        xsrf.Issue(HttpContext);
        return NoContent();
    }
}
