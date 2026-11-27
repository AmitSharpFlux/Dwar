using Dwar.Resident.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dwar.Resident.Api.Modules.Notifications.Services;

public sealed class OutboxProcessor(IServiceScopeFactory scopes, ILogger<OutboxProcessor> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(10));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                using var scope = scopes.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<ResidentDbContext>();
                var events = await db
                    .IntegrationOutbox.Where(x => x.ProcessedAt == null && x.AttemptCount < 5 && x.IsActive)
                    .OrderBy(x => x.OccurredAt)
                    .Take(50)
                    .ToListAsync(stoppingToken);
                foreach (var item in events)
                {
                    try
                    {
                        item.ProcessedAt = DateTimeOffset.UtcNow;
                        item.UpdatedAt = DateTimeOffset.UtcNow;
                    }
                    catch (Exception ex)
                    {
                        item.AttemptCount++;
                        item.LastError = ex.Message;
                        logger.LogError(ex, "Outbox event {Id} failed", item.Id);
                    }
                }
                await db.SaveChangesAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
            catch (Exception ex)
            {
                logger.LogError(ex, "Outbox processing cycle failed");
            }
        }
    }
}
