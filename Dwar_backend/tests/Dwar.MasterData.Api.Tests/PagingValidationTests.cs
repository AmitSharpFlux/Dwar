using System.ComponentModel.DataAnnotations;
using System.Reflection;
using DepartmentsController = Dwar.MasterData.Api.Modules.Departments.Controllers.DepartmentsController;
using IdentityDropdownsController = Dwar.Identity.Api.Modules.Dropdowns.Controllers.DropdownsController;
using LookupTypesController = Dwar.MasterData.Api.Modules.LookupManagement.Controllers.LookupTypesController;
using LookupValuesController = Dwar.MasterData.Api.Modules.LookupManagement.Controllers.LookupValuesController;
using MasterDataDropdownsController = Dwar.MasterData.Api.Modules.Dropdowns.Controllers.DropdownsController;
using PermissionsController = Dwar.Identity.Api.Modules.Permissions.Controllers.PermissionsController;
using RolesController = Dwar.Identity.Api.Modules.Roles.Controllers.RolesController;
using UsersController = Dwar.Identity.Api.Modules.Users.Controllers.UsersController;

namespace Dwar.MasterData.Api.Tests;

public sealed class PagingValidationTests
{
    public static TheoryData<Type, string> ListActions =>
        new()
        {
            { typeof(DepartmentsController), "GetPaged" },
            { typeof(LookupTypesController), "GetPaged" },
            { typeof(LookupValuesController), "GetPaged" },
            { typeof(MasterDataDropdownsController), "Get" },
            { typeof(UsersController), "List" },
            { typeof(RolesController), "List" },
            { typeof(PermissionsController), "List" },
            { typeof(IdentityDropdownsController), "Get" },
        };

    [Theory]
    [MemberData(nameof(ListActions))]
    public void EveryListAction_RequiresPositiveBoundedPaging(Type controllerType, string methodName)
    {
        var method = controllerType.GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public)!;
        var page = method.GetParameters().Single(parameter => parameter.Name == "page");
        var pageSize = method.GetParameters().Single(parameter => parameter.Name == "pageSize");
        var pageRange = page.GetCustomAttribute<RangeAttribute>();
        var pageSizeRange = pageSize.GetCustomAttribute<RangeAttribute>();

        Assert.NotNull(pageRange);
        Assert.Equal(1, pageRange.Minimum);
        Assert.NotNull(pageSizeRange);
        Assert.Equal(1, pageSizeRange.Minimum);
        Assert.Equal(100, pageSizeRange.Maximum);
        Assert.Equal(1, page.DefaultValue);
        Assert.Equal(20, pageSize.DefaultValue);
    }
}
