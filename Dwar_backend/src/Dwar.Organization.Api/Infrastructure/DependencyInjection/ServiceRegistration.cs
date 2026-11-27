using Dwar.Organization.Api.Infrastructure.Persistence;
using Dwar.Organization.Api.Modules.Communities.Repositories;
using Dwar.Organization.Api.Modules.Communities.Services;
using Dwar.Organization.Api.Modules.Dashboard.Repositories;
using Dwar.Organization.Api.Modules.Dashboard.Services;
using Dwar.Organization.Api.Modules.Organizations.Repositories;
using Dwar.Organization.Api.Modules.Organizations.Services;

namespace Dwar.Organization.Api.Infrastructure.DependencyInjection;

public static class ServiceRegistration
{
    public static IServiceCollection AddOrganizationModules(this IServiceCollection services)
    {
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IDashboardRepository, DashboardRepository>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IOrganizationRepository, OrganizationRepository>();
        services.AddScoped<IOrganizationService, OrganizationService>();
        services.AddScoped<ICommunityRepository, CommunityRepository>();
        services.AddScoped<ICommunityService, CommunityService>();
        return services;
    }
}
