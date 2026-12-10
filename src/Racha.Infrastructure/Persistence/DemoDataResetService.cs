using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Racha.Infrastructure.Persistence;

/// <summary>
/// Puts the public demo account back once a day, for an API that stays up that long.
/// (On Render's free plan the API restarts after every idle period, and also resets on startup.)
/// </summary>
public sealed class DemoDataResetService(IServiceScopeFactory scopeFactory, ILogger<DemoDataResetService> logger)
    : BackgroundService
{
    public static readonly TimeSpan Interval = TimeSpan.FromHours(24);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<DatabaseSeeder>().ResetAsync(stoppingToken);
                logger.LogInformation("Demo data reset.");
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogError(exception, "Demo data reset failed; trying again in {Interval}.", Interval);
            }
        }
    }
}
