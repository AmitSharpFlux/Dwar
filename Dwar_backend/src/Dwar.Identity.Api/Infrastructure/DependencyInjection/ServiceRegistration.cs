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
using Dwar.Identity.Api.Modules.Email;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Dwar.Identity.Api.Infrastructure.DependencyInjection;

public static class ServiceRegistration
{
    public static IServiceCollection AddIdentityModule(this IServiceCollection services, IConfiguration? configuration = null)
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
        // Email: SMTP when Email:Host is set, otherwise saved as .eml files in Email:PickupFolder.
        var email = configuration?.GetSection("Email").Get<EmailOptions>() ?? new EmailOptions();
        services.AddSingleton(email);
        if (email.SmtpConfigured)
            services.AddSingleton<IEmailTransport, SmtpEmailTransport>();
        else
            services.AddSingleton<IEmailTransport, PickupFolderEmailTransport>();
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<AccountEmails>();
        services.AddScoped<PasswordResetService>();
        services.AddHostedService<EmailWorker>();
        return services;
    }
}
