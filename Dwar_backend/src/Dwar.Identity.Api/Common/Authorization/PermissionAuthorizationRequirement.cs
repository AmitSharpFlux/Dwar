using Microsoft.AspNetCore.Authorization;

namespace Dwar.Identity.Api.Common.Authorization;

public sealed class PermissionAuthorizationRequirement(string permission) : IAuthorizationRequirement
{
    public string Permission { get; } = permission;
}
