using Dwar.Resident.Api.Infrastructure.External;
using Dwar.Resident.Api.Infrastructure.Persistence;
using Dwar.Resident.Api.Modules.Billing.Services;
using Dwar.Resident.Api.Modules.Buildings.Repositories;
using Dwar.Resident.Api.Modules.Buildings.Services;
using Dwar.Resident.Api.Modules.Email;
using Dwar.Resident.Api.Modules.Files.Services;
using Dwar.Resident.Api.Modules.Gate.Services;
using Dwar.Resident.Api.Modules.Helpdesk.Services;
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
        s.AddSingleton(TimeProvider.System);
        s.AddScoped<GateSupport>();
        s.AddScoped<GateDeskService>();
        s.AddScoped<ResidentGateService>();
        s.AddHostedService<GateExpiryService>();
        // Push notifications (Firebase). Off until Firebase:CredentialsPath or Firebase:CredentialsJson is set.
        var firebase = c.GetSection("Firebase").Get<FirebaseOptions>() ?? new FirebaseOptions();
        s.AddSingleton(firebase);
        if (firebase.IsConfigured)
            s.AddSingleton<IPushSender, FirebasePushSender>();
        else
            s.AddSingleton<IPushSender, DisabledPushSender>();
        s.AddSingleton(NotificationTexts.Shared);
        s.AddScoped<PushDispatcher>();
        s.AddHostedService<PushWorker>();
        s.AddHostedService<OutboxProcessor>();
        // Uploaded files: local disk now (Storage:LocalRoot). For S3, register an S3 IFileStorage here when Storage:Provider is "S3".
        var storage = c.GetSection("Storage").Get<StorageOptions>() ?? new StorageOptions();
        s.AddSingleton(storage);
        s.AddSingleton<IFileStorage, LocalFileStorage>();
        s.AddSingleton(sp => new FileLinks(storage, c["Jwt:SigningKey"], sp.GetRequiredService<TimeProvider>()));
        s.AddScoped<FileService>();
        s.AddHostedService<FileCleanupService>();
        // Email: SMTP when Email:Host is set, otherwise saved as .eml files in Email:PickupFolder.
        var email = c.GetSection("Email").Get<EmailOptions>() ?? new EmailOptions();
        s.AddSingleton(email);
        if (email.SmtpConfigured)
            s.AddSingleton<IEmailTransport, SmtpEmailTransport>();
        else
            s.AddSingleton<IEmailTransport, PickupFolderEmailTransport>();
        s.AddScoped<RegistrationEmails>();
        s.AddScoped<HelpdeskService>();
        s.AddHostedService<HelpdeskAutoCloseService>();
        s.AddScoped<BillingService>();
        s.AddHostedService<BillingJobsService>();
        s.AddHostedService<EmailWorker>();
        return s;
    }
}
