using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Quites.Infrastructure.Persistence;

/// <summary>
/// Every hour, deletes the demo copies of visitors who left without logging out
/// (older than <see cref="MaxAge"/>). Logging out deletes a copy right away.
/// </summary>
public sealed class DemoSandboxCleanupService(IServiceScopeFactory scopeFactory, ILogger<DemoSandboxCleanupService> logger)
    : BackgroundService
{
    public static readonly TimeSpan MaxAge = TimeSpan.FromHours(6);
    private static readonly TimeSpan Interval = TimeSpan.FromHours(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Runs once at startup too: on Render's free plan the API restarts after every idle period.
        do
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var deleted = await scope.ServiceProvider.GetRequiredService<DemoSandbox>()
                    .DeleteOlderThanAsync(MaxAge, stoppingToken);
                if (deleted > 0)
                {
                    logger.LogInformation("Deleted {Count} abandoned demo copies.", deleted);
                }
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogError(exception, "Cleaning up demo copies failed; trying again in {Interval}.", Interval);
            }
        }
        while (await WaitAsync(stoppingToken));
    }

    private static async Task<bool> WaitAsync(CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(Interval, stoppingToken);
            return true;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }
}
