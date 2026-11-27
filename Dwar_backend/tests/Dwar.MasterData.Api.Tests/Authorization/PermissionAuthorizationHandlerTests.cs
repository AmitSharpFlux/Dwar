using System.Security.Claims;
using Dwar.MasterData.Api.Common.Authorization;
using Microsoft.AspNetCore.Authorization;

namespace Dwar.MasterData.Api.Tests.Authorization;

public sealed class PermissionAuthorizationHandlerTests
{
    public static TheoryData<string[], string, bool> PermissionScenarios =>
        new()
        {
            { AllPermissions(), PermissionCodes.DepartmentsUpdate, true },
            { ViewPermissions(), PermissionCodes.DepartmentsView, true },
            { ViewPermissions(), PermissionCodes.DepartmentsUpdate, false },
            { [PermissionCodes.LookupTypesView], PermissionCodes.DepartmentsView, false },
            { [PermissionCodes.DepartmentsView], PermissionCodes.DepartmentsUpdate, false },
            { [], PermissionCodes.DepartmentsView, false },
        };

    [Theory]
    [MemberData(nameof(PermissionScenarios))]
    public async Task Permission_claim_must_exactly_match_required_policy(
        string[] grantedPermissions,
        string requiredPermission,
        bool expected
    )
    {
        var identity = new ClaimsIdentity(grantedPermissions.Select(value => new Claim("permission", value)), "test");
        var requirement = new PermissionAuthorizationRequirement(requiredPermission);
        var context = new AuthorizationHandlerContext([requirement], new ClaimsPrincipal(identity), null);

        await new PermissionAuthorizationHandler().HandleAsync(context);

        Assert.Equal(expected, context.HasSucceeded);
    }

    private static string[] ViewPermissions() =>
        [PermissionCodes.DepartmentsView, PermissionCodes.LookupTypesView, PermissionCodes.LookupValuesView];

    private static string[] AllPermissions() =>
        typeof(PermissionCodes).GetFields().Select(field => (string)field.GetValue(null)!).ToArray();
}
