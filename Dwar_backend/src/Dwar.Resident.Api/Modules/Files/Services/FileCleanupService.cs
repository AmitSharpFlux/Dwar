using Dwar.Resident.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dwar.Resident.Api.Modules.Files.Services;

/// <summary>
/// Hourly: deletes uploads that were never attached to anything (after a day) and files that were removed or
/// replaced (after a week, so an accidental removal can still be undone by support).
/// </summary>
public sealed class FileCleanupService(IServiceScopeFactory scopes, ILogger<FileCleanupService> logger) : BackgroundService
{
    public static readonly TimeSpan UnattachedFor = TimeSpan.FromDays(1);
    public static readonly TimeSpan RemovedFor = TimeSpan.FromDays(7);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1));
        do
        {
            try
            {
                using var scope = scopes.CreateScope();
                var deleted = await CleanAsync(
                    scope.ServiceProvider.GetRequiredService<ResidentDbContext>(),
                    scope.ServiceProvider.GetRequiredService<IFileStorage>(),
                    scope.ServiceProvider.GetRequiredService<TimeProvider>().GetUtcNow(),
                    stoppingToken
                );
                if (deleted > 0)
                    logger.LogInformation("Deleted {Count} unused files", deleted);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
            catch (Exception ex)
            {
                logger.LogError(ex, "File clean-up failed");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    public static async Task<int> CleanAsync(ResidentDbContext db, IFileStorage storage, DateTimeOffset now, CancellationToken ct)
    {
        var unattachedBefore = now - UnattachedFor;
        var removedBefore = now - RemovedFor;
        var files = await db
            .StoredFiles.Where(x =>
                x.OwnerId == null && x.CreatedAt < unattachedBefore || !x.IsActive && (x.UpdatedAt ?? x.CreatedAt) < removedBefore
            )
            .Take(500)
            .ToListAsync(ct);
        foreach (var file in files)
            await storage.DeleteAsync(file.StorageKey, ct);
        db.StoredFiles.RemoveRange(files);
        await db.SaveChangesAsync(ct);
        return files.Count;
    }
}
