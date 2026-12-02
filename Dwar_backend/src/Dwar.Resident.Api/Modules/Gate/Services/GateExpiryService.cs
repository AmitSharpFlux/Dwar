using Dwar.Resident.Api.Infrastructure.Persistence;
using Dwar.Resident.Api.Modules.Gate.Entities;
using Microsoft.EntityFrameworkCore;

namespace Dwar.Resident.Api.Modules.Gate.Services;

/// <summary>Stores EXPIRED on walk-in requests nobody answered in time (reads already show them as expired).</summary>
public sealed class GateExpiryService(IServiceScopeFactory scopes, TimeProvider clock, ILogger<GateExpiryService> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                using var scope = scopes.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<ResidentDbContext>();
                var cutoff = clock.GetUtcNow() - GateSupport.ApprovalTimeout;
                var stale = await db
                    .GateVisits.Where(x => x.Status == VisitStatuses.PendingApproval && x.RequestedAt < cutoff)
                    .Take(200)
                    .ToListAsync(stoppingToken);
                foreach (var v in stale)
                {
                    v.Status = VisitStatuses.Expired;
                    v.UpdatedAt = clock.GetUtcNow();
                    v.Version = Guid.NewGuid();
                }
                if (stale.Count > 0)
                    await db.SaveChangesAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
            catch (DbUpdateConcurrencyException)
            {
                // A resident or guard acted on one of them at the same moment; the next tick picks up the rest.
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Gate expiry cycle failed");
            }
        }
    }
}
