using System.ComponentModel.DataAnnotations;
using Dwar.Identity.Api.Common;
using Dwar.Identity.Api.Modules.Permissions.Dtos;
using Dwar.Identity.Api.Modules.Permissions.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dwar.Identity.Api.Modules.Permissions.Controllers;

[ApiController, Route("api/permissions")]
public sealed class PermissionsController(IPermissionService service) : ControllerBase
{
    [HttpGet, Authorize(Policy = "USERS_VIEW")]
    public async Task<ActionResult<ApiResponse<PagedResult<PermissionDto>>>> List(
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        [FromQuery, StringLength(200)] string? search = null,
        CancellationToken ct = default
    ) => Ok(ApiResponse<PagedResult<PermissionDto>>.Ok(await service.SearchAsync(search, page, pageSize, ct)));
}
