using Microsoft.AspNetCore.Authorization;

namespace Dwar.Resident.Api.Common.Authorization;

public sealed class PermissionAuthorizationRequirement(string permission) : IAuthorizationRequirement
{
    public string Permission { get; } = permission;
}
