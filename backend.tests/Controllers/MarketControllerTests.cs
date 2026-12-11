using backend.Controllers;
using backend.Dtos;
using backend.Gateways.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;

namespace Backend.Tests.Controllers;

public class MarketControllerTests
{
    private readonly IFinnhubGateway _finnhub = Substitute.For<IFinnhubGateway>();
    private readonly MarketController _controller;

    public MarketControllerTests()
    {
        _controller = new MarketController(_finnhub);
    }

    [Fact]
    public async Task GetQuoteAsync_ValidSymbol_ReturnsOkWithQuoteFromFinnhub()
    {
        var cts = new CancellationTokenSource();
        var quote = new StockQuote(150.25m, 148.10m, new DateTime(2026, 12, 4, 21, 0, 0, DateTimeKind.Utc));
        _finnhub.GetQuoteAsync("AAPL", cts.Token).Returns(quote);

        var result = await _controller.GetQuote("AAPL", cts.Token);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(StatusCodes.Status200OK, ok.StatusCode);
        Assert.Same(quote, ok.Value);
        await _finnhub.Received(1).GetQuoteAsync("AAPL", cts.Token);
    }

    [Fact]
    public async Task GetQuoteAsync_WhenQuoteIsUnavailable_ReturnsNullQuote()
    {
        _finnhub.GetQuoteAsync("NOPE", Arg.Any<CancellationToken>()).Returns((StockQuote?)null);

        var result = await _controller.GetQuote("NOPE", CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(StatusCodes.Status200OK, ok.StatusCode);
        Assert.Null(ok.Value);
    }

    [Fact]
    public async Task GetComparisonData_KnownSymbol_ReturnsOkWithDataFromFinnhub()
    {
        var cts = new CancellationTokenSource();
        var data = new StockComparisonData(
            "AAPL", "Apple Inc", null, "Technology", "NASDAQ", 150m, 1.5m, 3_500_000m,
            200m, 120m, 12m, 30m, 6m, 40m, 0.5m, 24m, 150m, 6m, 1.4m, 1.2m, 50m);
        _finnhub.GetComparisonDataAsync("AAPL", cts.Token).Returns(data);

        var result = await _controller.GetComparisonData("AAPL", cts.Token);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(data, ok.Value);
        await _finnhub.Received(1).GetComparisonDataAsync("AAPL", cts.Token);
    }

    [Fact]
    public async Task GetComparisonData_UnknownSymbol_ReturnsNotFound()
    {
        _finnhub.GetComparisonDataAsync("NOPE", Arg.Any<CancellationToken>()).Returns((StockComparisonData?)null);

        var result = await _controller.GetComparisonData("NOPE", CancellationToken.None);

        Assert.IsType<NotFoundResult>(result.Result);
    }
}
