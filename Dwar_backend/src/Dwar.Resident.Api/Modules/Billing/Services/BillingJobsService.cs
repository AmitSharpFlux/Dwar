namespace Dwar.Resident.Api.Modules.Billing.Services;

/// <summary>Every 30 minutes: automatic monthly bills, late fees and payment reminders.</summary>
public sealed class BillingJobsService(IServiceScopeFactory scopes, ILogger<BillingJobsService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(30));
        do
        {
            try
            {
                using var scope = scopes.CreateScope();
                var (generated, lateFees, reminders) = await scope.ServiceProvider.GetRequiredService<BillingService>().RunJobsAsync(stoppingToken);
                if (generated + lateFees + reminders > 0)
                    logger.LogInformation("Billing: {Generated} bills generated, {LateFees} late fees, {Reminders} reminders", generated, lateFees, reminders);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
            catch (Exception ex)
            {
                logger.LogError(ex, "Billing jobs failed");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
