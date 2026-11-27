using Dwar.MasterData.Api.Infrastructure.Persistence;
using Dwar.MasterData.Api.Modules.Departments.Repositories;
using Dwar.MasterData.Api.Modules.Departments.Services;
using Dwar.MasterData.Api.Modules.Dropdowns.Services;
using Dwar.MasterData.Api.Modules.Dropdowns.Services.Providers;
using Dwar.MasterData.Api.Modules.LookupManagement.Repositories;
using Dwar.MasterData.Api.Modules.LookupManagement.Services;

namespace Dwar.MasterData.Api.Infrastructure.DependencyInjection;

public static class ServiceRegistration
{
    public static IServiceCollection AddMasterDataModules(this IServiceCollection services)
    {
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<ILookupTypeRepository, LookupTypeRepository>();
        services.AddScoped<ILookupValueRepository, LookupValueRepository>();
        services.AddScoped<IDepartmentRepository, DepartmentRepository>();
        services.AddScoped<ILookupTypeService, LookupTypeService>();
        services.AddScoped<ILookupValueService, LookupValueService>();
        services.AddScoped<IDepartmentService, DepartmentService>();
        services.AddScoped<IGenericLookupDropdownService, GenericLookupDropdownService>();

        services.AddKeyedScoped<IDropdownProvider, DepartmentDropdownProvider>("departments");

        return services;
    }
}
