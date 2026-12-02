using System.Security.Claims;
using Dwar.Resident.Api.Common;
using Dwar.Resident.Api.Modules.Gate.Services;
using Microsoft.AspNetCore.Mvc;

namespace Dwar.Resident.Api.Modules.Gate.Controllers;

internal static class GateResults
{
    public static IActionResult ToAction<T>(this ControllerBase c, GateResult<T> r, int successStatus = 200) =>
        r.Error switch
        {
            GateError.None => c.StatusCode(successStatus, ApiResponse<T>.Ok(r.Value!, r.Message)),
            GateError.NotFound => c.NotFound(ApiResponse<T>.Fail(r.Message!)),
            GateError.Conflict => c.Conflict(ApiResponse<T>.Fail(r.Message!)),
            _ => c.BadRequest(ApiResponse<T>.Fail(r.Message!)),
        };

    public static Guid UserId(this ControllerBase c) =>
        Guid.Parse(c.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? c.User.FindFirstValue("sub")!);
}
