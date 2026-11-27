using Dwar.Identity.Api.Infrastructure.Persistence;
using Dwar.Identity.Api.Modules.Auth.Entities;
using Dwar.Identity.Api.Modules.Auth.Repositories;
using Dwar.Identity.Api.Modules.Auth.Services;
using Dwar.Identity.Api.Modules.Dropdowns.Services;
using Dwar.Identity.Api.Modules.Dropdowns.Services.Providers;
using Dwar.Identity.Api.Modules.Permissions.Repositories;
using Dwar.Identity.Api.Modules.Permissions.Services;
using Dwar.Identity.Api.Modules.Roles.Repositories;
using Dwar.Identity.Api.Modules.Roles.Services;
using Dwar.Identity.Api.Modules.Users.Repositories;
using Dwar.Identity.Api.Modules.Users.Services;
using Microsoft.AspNetCore.Identity;

namespace Dwar.Identity.Api.Infrastructure.DependencyInjection;

public static class ServiceRegistration
{
    public static IServiceCollection AddIdentityModule(this IServiceCollection services)
    {
        services.AddScoped<IAuthRepository, AuthRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IRoleRepository, RoleRepository>();
        services.AddScoped<IRoleService, RoleService>();
        services.AddScoped<IPermissionRepository, PermissionRepository>();
        services.AddScoped<IPermissionService, PermissionService>();
        services.AddKeyedScoped<IDropdownProvider, RoleDropdownProvider>("roles");
        services.AddKeyedScoped<IDropdownProvider, UserDropdownProvider>("users");
        services.AddKeyedScoped<IDropdownProvider, PermissionDropdownProvider>("permissions");
        services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
        return services;
    }
}
