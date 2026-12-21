using backend.BackgroundServices;
using backend.Configuration;
using backend.Data.Repositories.Interfaces;
using backend.Gateways.Interfaces;
using backend.Models;
using backend.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace Backend.Tests.BackgroundServices;

public class PriceAlertBackgroundServiceTests
{
    private static ServiceProvider CreateProvider(IPriceAlertRepository priceAlerts)
    {
        var uow = Substitute.For<IUnitOfWork>();
        uow.PriceAlerts.Returns(priceAlerts);

        var services = new ServiceCollection();
        services.AddSingleton(uow);
        services.AddSingleton(Substitute.For<IFinnhubGateway>());
        services.AddSingleton(Substitute.For<IEmailSender>());
        services.AddSingleton<ILogger<PriceAlertChecker>>(NullLogger<PriceAlertChecker>.Instance);
        services.AddScoped<PriceAlertChecker>();
        return services.BuildServiceProvider();
    }

    private static PriceAlertBackgroundService CreateService(
        IServiceScopeFactory scopeFactory,
        int intervalSeconds = 1,
        ILogger<PriceAlertBackgroundService>? logger = null)
        => new(
            scopeFactory,
            Options.Create(new PriceAlertOptions { CheckIntervalSeconds = intervalSeconds }),
            logger ?? NullLogger<PriceAlertBackgroundService>.Instance);

    [Fact]
    public async Task StartAsync_StoppedBeforeFirstTick_DoesNotCheckAlerts()
    {
        var priceAlerts = Substitute.For<IPriceAlertRepository>();
        using var provider = CreateProvider(priceAlerts);
        var service = CreateService(provider.GetRequiredService<IServiceScopeFactory>(), intervalSeconds: 60);

        await service.StartAsync(CancellationToken.None);
        await service.StopAsync(CancellationToken.None);

        await priceAlerts.DidNotReceive().GetActiveAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RunningTick_ExecutesAlertCheck()
    {
        var checkedOnce = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var priceAlerts = Substitute.For<IPriceAlertRepository>();
        priceAlerts.GetActiveAsync(Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                checkedOnce.TrySetResult(true);
                return Task.FromResult(new List<PriceAlert>());
            });
        using var provider = CreateProvider(priceAlerts);
        var service = CreateService(provider.GetRequiredService<IServiceScopeFactory>());

        await service.StartAsync(CancellationToken.None);
        await checkedOnce.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await service.StopAsync(CancellationToken.None);

        await priceAlerts.Received().GetActiveAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RunningTick_WhenCheckFails_LogsAndRetriesOnNextTick()
    {
        var calls = 0;
        var retried = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var priceAlerts = Substitute.For<IPriceAlertRepository>();
        priceAlerts.GetActiveAsync(Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                if (Interlocked.Increment(ref calls) == 1)
                {
                    return Task.FromException<List<PriceAlert>>(new InvalidOperationException("Checker failed"));
                }

                retried.TrySetResult(true);
                return Task.FromResult(new List<PriceAlert>());
            });
        using var provider = CreateProvider(priceAlerts);
        var logger = Substitute.For<ILogger<PriceAlertBackgroundService>>();
        var service = CreateService(provider.GetRequiredService<IServiceScopeFactory>(), logger: logger);

        await service.StartAsync(CancellationToken.None);
        await retried.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await service.StopAsync(CancellationToken.None);

        Assert.True(calls >= 2);
        Assert.Contains(logger.ReceivedCalls(), c => c.GetArguments()[0] is LogLevel.Error);
    }

    [Fact]
    public async Task RunningTick_WhenCancelledDuringCheck_StopsWithoutLoggingFailure()
    {
        var checkStarted = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var priceAlerts = Substitute.For<IPriceAlertRepository>();
        priceAlerts.GetActiveAsync(Arg.Any<CancellationToken>())
            .Returns(async callInfo =>
            {
                checkStarted.TrySetResult(true);
                await Task.Delay(Timeout.InfiniteTimeSpan, callInfo.Arg<CancellationToken>());
                return new List<PriceAlert>();
            });
        using var provider = CreateProvider(priceAlerts);
        var logger = Substitute.For<ILogger<PriceAlertBackgroundService>>();
        var service = CreateService(provider.GetRequiredService<IServiceScopeFactory>(), logger: logger);

        await service.StartAsync(CancellationToken.None);
        await checkStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await service.StopAsync(CancellationToken.None);

        await priceAlerts.Received().GetActiveAsync(Arg.Any<CancellationToken>());
        Assert.DoesNotContain(logger.ReceivedCalls(), c => c.GetArguments()[0] is LogLevel.Error);
    }
}
