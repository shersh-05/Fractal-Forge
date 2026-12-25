using FractalForge.Infrastructure.Jobs;

namespace FractalForge.Web.Services;

internal sealed class GenerationJobCleanupService(GenerationJobManager jobManager) : BackgroundService
{
    private static readonly TimeSpan CleanupInterval = TimeSpan.FromMinutes(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(CleanupInterval);

        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
                jobManager.CleanupExpiredJobs();
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        { }
    }
}