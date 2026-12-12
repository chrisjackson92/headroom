using Microsoft.AspNetCore.Mvc;

namespace Headroom.Api.Http;

/// <summary>Placeholder response for contract-stub actions (EVO-002 item 3).</summary>
internal static class StubResults
{
    public static ObjectResult NotImplementedStub(this ControllerBase controller) =>
        controller.Problem(statusCode: StatusCodes.Status501NotImplemented, detail: "This route is not implemented yet.");
}
