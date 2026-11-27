using Microsoft.AspNetCore.Authorization;

namespace Dwar.Organization.Api.Common.Authorization;

public sealed class PermissionAuthorizationRequirement(string permission) : IAuthorizationRequirement
{
    public string Permission { get; } = permission;
}
