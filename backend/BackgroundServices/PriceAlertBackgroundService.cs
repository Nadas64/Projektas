using backend.Configuration;
using backend.Services;
using Microsoft.Extensions.Options;

namespace backend.BackgroundServices;

public class PriceAlertBackgroundService(
    IServiceScopeFactory scopeFactory,
    IOptions<PriceAlertOptions> options,
    ILogger<PriceAlertBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(Math.Max(1, options.Value.CheckIntervalSeconds));
        logger.LogInformation("Price alert checker started; running every {Interval}.", interval);

        using var timer = new PeriodicTimer(interval);

        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    await using var scope = scopeFactory.CreateAsyncScope();
                    var checker = scope.ServiceProvider.GetRequiredService<PriceAlertChecker>();
                    await checker.CheckAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Price alert check failed; retrying on the next tick.");
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            //
        }
    }
}
