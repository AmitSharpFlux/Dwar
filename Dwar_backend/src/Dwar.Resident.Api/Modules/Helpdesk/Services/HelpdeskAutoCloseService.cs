namespace Dwar.Resident.Api.Modules.Helpdesk.Services;

/// <summary>Every 15 minutes: closes tickets resolved more than 7 days ago that the resident did not reopen.</summary>
public sealed class HelpdeskAutoCloseService(IServiceScopeFactory scopes, ILogger<HelpdeskAutoCloseService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(15));
        do
        {
            try
            {
                using var scope = scopes.CreateScope();
                var closed = await scope.ServiceProvider.GetRequiredService<HelpdeskService>().AutoCloseAsync(stoppingToken);
                if (closed > 0)
                    logger.LogInformation("Closed {Count} resolved helpdesk tickets", closed);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
            catch (Exception ex)
            {
                logger.LogError(ex, "Helpdesk auto-close failed");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
