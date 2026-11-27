using Dwar.Resident.Api.Infrastructure.External;
using Dwar.Resident.Api.Infrastructure.Persistence;
using Dwar.Resident.Api.Modules.Buildings.Repositories;
using Dwar.Resident.Api.Modules.Buildings.Services;
using Dwar.Resident.Api.Modules.Notifications.Services;
using Dwar.Resident.Api.Modules.Reports.Services;
using Dwar.Resident.Api.Modules.Residents.Repositories;
using Dwar.Resident.Api.Modules.Residents.Services;
using Dwar.Resident.Api.Modules.Units.Repositories;
using Dwar.Resident.Api.Modules.Units.Services;

namespace Dwar.Resident.Api.Infrastructure.DependencyInjection;

public static class ServiceRegistration
{
    public static IServiceCollection AddResidentModules(this IServiceCollection s, IConfiguration c)
    {
        s.AddHttpContextAccessor();
        s.AddHttpClient("IdentityApi", x => x.BaseAddress = new(c["Services:IdentityApi"]!));
        s.AddHttpClient("MasterDataApi", x => x.BaseAddress = new(c["Services:MasterDataApi"]!));
        s.AddHttpClient("OrganizationApi", x => x.BaseAddress = new(c["Services:OrganizationApi"]!));
        s.AddScoped<IExternalDirectory, ExternalDirectory>();
        s.AddScoped<IUnitOfWork, UnitOfWork>();
        s.AddScoped<IBuildingRepository, BuildingRepository>();
        s.AddScoped<IBuildingService, BuildingService>();
        s.AddScoped<IUnitRepository, UnitRepository>();
        s.AddScoped<IUnitService, UnitService>();
        s.AddScoped<IResidentRepository, ResidentRepository>();
        s.AddScoped<IResidentService, ResidentService>();
        s.AddScoped<IResidentReportService, ResidentReportService>();
        s.AddHostedService<OutboxProcessor>();
        return s;
    }
}
