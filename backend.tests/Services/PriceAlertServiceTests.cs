using backend.Data.Repositories.Interfaces;
using backend.Dtos;
using backend.Enums;
using backend.Exceptions;
using backend.Models;
using backend.Services;
using Microsoft.AspNetCore.Http;
using NSubstitute;

namespace Backend.Tests.Services;

public class PriceAlertServiceTests
{
    private readonly User _user = new() { Id = 1, Username = "alice" };
    private readonly List<PriceAlert> _alerts = [];
    private readonly IUnitOfWork _uow = Substitute.For<IUnitOfWork>();
    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly IPriceAlertRepository _priceAlerts = Substitute.For<IPriceAlertRepository>();
    private readonly PriceAlertService _service;

    public PriceAlertServiceTests()
    {
        _users.GetByUsernameAsync("alice").Returns(_user);

        // Make the substitute behave like the real repository: it reads and mutates the same list.
        _priceAlerts.GetByUserAndSymbolAsync(Arg.Any<int>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(ci => Task.FromResult(_alerts
                .Where(a => a.UserId == ci.ArgAt<int>(0) && a.Symbol == ci.ArgAt<string>(1))
                .ToList()));
        _priceAlerts.GetByIdAsync(Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(ci => Task.FromResult(_alerts.FirstOrDefault(a => a.Id == ci.Arg<int>())));
        _priceAlerts.When(r => r.Remove(Arg.Any<PriceAlert>()))
            .Do(ci => _alerts.Remove(ci.Arg<PriceAlert>()));
        _priceAlerts.When(r => r.AddAsync(Arg.Any<PriceAlert>(), Arg.Any<CancellationToken>()))
            .Do(ci =>
            {
                var alert = ci.Arg<PriceAlert>();
                alert.Id = _alerts.Count + 1;
                _alerts.Add(alert);
            });

        _uow.Users.Returns(_users);
        _uow.PriceAlerts.Returns(_priceAlerts);

        _service = new PriceAlertService(_uow);
    }

    private PriceAlert AddAlert(
        string symbol = "AAPL",
        decimal targetPrice = 200m,
        AlertCondition condition = AlertCondition.Above,
        int userId = 1)
    {
        var alert = new PriceAlert
        {
            Id = _alerts.Count + 1,
            UserId = userId,
            Symbol = symbol,
            TargetPrice = targetPrice,
            Condition = condition,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        _alerts.Add(alert);
        return alert;
    }

    [Fact]
    public async Task GetAlertsAsync_ReturnsMappedAlertsForSymbol()
    {
        AddAlert();
        AddAlert(targetPrice: 150m, condition: AlertCondition.Below);

        var result = await _service.GetAlertsAsync("alice", " aapl ");

        Assert.Equal(2, result.Count);
        Assert.Equal(200m, result[0].TargetPrice);
        Assert.Equal(AlertCondition.Above, result[0].Direction);
        Assert.Equal(AlertCondition.Below, result[1].Direction);
    }

    [Fact]
    public async Task GetAlertsAsync_UnknownUser_Throws404()
    {
        var ex = await Assert.ThrowsAsync<AppException>(() => _service.GetAlertsAsync("bob", "AAPL"));

        Assert.Equal(StatusCodes.Status404NotFound, ex.StatusCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task GetAlertsAsync_BlankSymbol_Throws400(string symbol)
    {
        var ex = await Assert.ThrowsAsync<AppException>(() => _service.GetAlertsAsync("alice", symbol));

        Assert.Equal(StatusCodes.Status400BadRequest, ex.StatusCode);
    }

    [Fact]
    public async Task CreateAsync_ValidRequest_AddsNormalizedAlert()
    {
        var request = new PriceAlertRequest(" aapl ", 200m, AlertCondition.Above);

        await _service.CreateAsync("alice", request);

        await _priceAlerts.Received().AddAsync(Arg.Is<PriceAlert>(a =>
            a.UserId == _user.Id &&
            a.Symbol == "AAPL" &&
            a.TargetPrice == 200m &&
            a.Condition == AlertCondition.Above &&
            a.IsActive));
        await _uow.Received().SaveChangesAsync();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public async Task CreateAsync_NonPositiveTargetPrice_Throws400(decimal targetPrice)
    {
        var request = new PriceAlertRequest("AAPL", targetPrice, AlertCondition.Above);

        var ex = await Assert.ThrowsAsync<AppException>(() => _service.CreateAsync("alice", request));

        Assert.Equal(StatusCodes.Status400BadRequest, ex.StatusCode);
        await _priceAlerts.DidNotReceive().AddAsync(Arg.Any<PriceAlert>());
    }

    [Fact]
    public async Task DeleteAsync_OwnAlert_RemovesAlert()
    {
        var alert = AddAlert();

        var result = await _service.DeleteAsync("alice", alert.Id);

        _priceAlerts.Received().Remove(alert);
        await _uow.Received().SaveChangesAsync();
        Assert.Empty(result);
    }

    [Fact]
    public async Task DeleteAsync_OtherUsersAlert_Throws404()
    {
        var alert = AddAlert(userId: 99);

        var ex = await Assert.ThrowsAsync<AppException>(() => _service.DeleteAsync("alice", alert.Id));

        Assert.Equal(StatusCodes.Status404NotFound, ex.StatusCode);
        _priceAlerts.DidNotReceive().Remove(Arg.Any<PriceAlert>());
    }

    [Fact]
    public async Task DeleteAsync_UnknownAlert_Throws404()
    {
        var ex = await Assert.ThrowsAsync<AppException>(() => _service.DeleteAsync("alice", 42));

        Assert.Equal(StatusCodes.Status404NotFound, ex.StatusCode);
        _priceAlerts.DidNotReceive().Remove(Arg.Any<PriceAlert>());
    }
}
