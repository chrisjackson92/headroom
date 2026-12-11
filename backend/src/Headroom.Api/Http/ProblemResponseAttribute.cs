using Microsoft.AspNetCore.Mvc;

namespace Headroom.Api.Http;

/// <summary>
/// Documents an RFC 9457 error response of an action (CON-001 §3). The OpenAPI transformer replaces the schema
/// with <c>HeadroomProblem</c> (or <c>HeadroomValidationProblem</c> for 422).
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
internal sealed class ProblemResponseAttribute(int statusCode)
    : ProducesResponseTypeAttribute(typeof(ProblemDetails), statusCode, ProblemJson)
{
    /// <summary>Media type of every error response.</summary>
    public const string ProblemJson = "application/problem+json";
}
