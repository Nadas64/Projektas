using backend.Data.Repositories.Interfaces;
using backend.Dtos;
using backend.Enums;
using backend.Gateways.Interfaces;
using backend.Models;
using backend.Services;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace Backend.Tests.Services;

public class PriceAlertCheckerTests
{
    private readonly List<PriceAlert> _alerts = [];
    private readonly IUnitOfWork _uow = Substitute.For<IUnitOfWork>();
    private readonly IPriceAlertRepository _priceAlerts = Substitute.For<IPriceAlertRepository>();
    private readonly IFinnhubGateway _finnhub = Substitute.For<IFinnhubGateway>();
    private readonly IEmailSender _emailSender = Substitute.For<IEmailSender>();
    private readonly PriceAlertChecker _checker;

    public PriceAlertCheckerTests()
    {
        _priceAlerts.GetActiveAsync(Arg.Any<CancellationToken>())
            .Returns(_ => Task.FromResult(_alerts.Where(a => a.IsActive).ToList()));

        _uow.PriceAlerts.Returns(_priceAlerts);

        _checker = new PriceAlertChecker(
            _uow,
            _finnhub,
            _emailSender,
            NullLogger<PriceAlertChecker>.Instance);
    }

    private PriceAlert AddAlert(
        decimal targetPrice = 200m,
        AlertCondition condition = AlertCondition.Above,
        string symbol = "AAPL",
        string? email = "alice@example.com")
    {
        var alert = new PriceAlert
        {
            Id = _alerts.Count + 1,
            UserId = 1,
            User = new User { Id = 1, Username = "alice", Email = email },
            Symbol = symbol,
            TargetPrice = targetPrice,
            Condition = condition,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        _alerts.Add(alert);
        return alert;
    }

    private void SetPrice(string symbol, decimal? price)
        => _finnhub.GetCurrentPriceAsync(symbol, Arg.Any<CancellationToken>()).Returns(price);

    [Fact]
    public async Task CheckAsync_AboveTargetHit_DeactivatesAlertAndEmailsOwner()
    {
        var alert = AddAlert(targetPrice: 200m, condition: AlertCondition.Above);
        SetPrice("AAPL", 250m);

        await _checker.CheckAsync();

        Assert.False(alert.IsActive);
        Assert.NotNull(alert.TriggeredAt);
        await _uow.Received().SaveChangesAsync(Arg.Any<CancellationToken>());
        await _emailSender.Received(1).SendAsync(
            Arg.Is<EmailMessage>(m => m.To == "alice@example.com" && m.Subject.Contains("AAPL")),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CheckAsync_BelowTargetHit_DeactivatesAlertAndEmailsOwner()
    {
        var alert = AddAlert(targetPrice: 200m, condition: AlertCondition.Below);
        SetPrice("AAPL", 150m);

        await _checker.CheckAsync();

        Assert.False(alert.IsActive);
        Assert.NotNull(alert.TriggeredAt);
        await _emailSender.Received(1).SendAsync(
            Arg.Is<EmailMessage>(m => m.To == "alice@example.com"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CheckAsync_AboveTargetNotHit_LeavesAlertActiveAndSendsNothing()
    {
        var alert = AddAlert(targetPrice: 200m, condition: AlertCondition.Above);
        SetPrice("AAPL", 150m);

        await _checker.CheckAsync();

        Assert.True(alert.IsActive);
        Assert.Null(alert.TriggeredAt);
        await _uow.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
        await _emailSender.DidNotReceive().SendAsync(Arg.Any<EmailMessage>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CheckAsync_BelowTargetNotHit_LeavesAlertActiveAndSendsNothing()
    {
        var alert = AddAlert(targetPrice: 200m, condition: AlertCondition.Below);
        SetPrice("AAPL", 250m);

        await _checker.CheckAsync();

        Assert.True(alert.IsActive);
        await _emailSender.DidNotReceive().SendAsync(Arg.Any<EmailMessage>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CheckAsync_TwoAlertsForSameSymbol_QuotesOnceAndEmailsBoth()
    {
        AddAlert(targetPrice: 200m);
        AddAlert(targetPrice: 300m);
        SetPrice("AAPL", 350m);

        await _checker.CheckAsync();

        await _finnhub.Received(1).GetCurrentPriceAsync("AAPL", Arg.Any<CancellationToken>());
        await _emailSender.Received(2).SendAsync(Arg.Any<EmailMessage>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CheckAsync_NoQuote_SkipsSymbol()
    {
        var alert = AddAlert(targetPrice: 200m);
        SetPrice("AAPL", null);

        await _checker.CheckAsync();

        Assert.True(alert.IsActive);
        await _emailSender.DidNotReceive().SendAsync(Arg.Any<EmailMessage>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CheckAsync_UserWithoutEmail_TriggersAlertButSendsNothing()
    {
        var alert = AddAlert(targetPrice: 200m, email: null);
        SetPrice("AAPL", 250m);

        await _checker.CheckAsync();

        Assert.False(alert.IsActive);
        Assert.NotNull(alert.TriggeredAt);
        await _emailSender.DidNotReceive().SendAsync(Arg.Any<EmailMessage>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CheckAsync_EmailFailure_DoesNotThrowAndStillProcessesOtherAlerts()
    {
        AddAlert(targetPrice: 200m);
        AddAlert(targetPrice: 300m);
        SetPrice("AAPL", 350m);
        _emailSender
            .SendAsync(Arg.Any<EmailMessage>(), Arg.Any<CancellationToken>())
            .Returns(
                Task.FromException(new InvalidOperationException("SMTP is down")),
                Task.CompletedTask);

        await _checker.CheckAsync();

        await _emailSender.Received(2).SendAsync(Arg.Any<EmailMessage>(), Arg.Any<CancellationToken>());
        Assert.All(_alerts, a => Assert.NotNull(a.TriggeredAt));
    }

    [Fact]
    public async Task CheckAsync_NoActiveAlerts_DoesNotCallFinnhub()
    {
        await _checker.CheckAsync();

        await _finnhub.DidNotReceive().GetCurrentPriceAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
        await _uow.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
