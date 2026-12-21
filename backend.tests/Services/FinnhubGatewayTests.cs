using System.Net;
using System.Text.Json;
using backend.Caching.Implementations;
using backend.Caching.Interfaces;
using backend.Dtos;
using backend.Gateways.Implementations;

namespace Backend.Tests.Services;

public class FinnhubGatewayTests
{
    [Fact]
    public async Task SearchSymbolsAsync_DuplicateSymbols_KeepsShortestDescription()
    {
        const string responseJson = """
            {
                "count": 3,
                "result": [
                    { "description": "APPLE INC (LONG FORM)", "displaySymbol": "AAPL", "symbol": "AAPL", "type": "Common Stock" },
                    { "description": "APPLE INC", "displaySymbol": "AAPL", "symbol": "AAPL", "type": "Common Stock" },
                    { "description": "MICROSOFT CORP", "displaySymbol": "MSFT", "symbol": "MSFT", "type": "Common Stock" }
                ]
            }
            """;
        var service = CreateService(responseJson);

        var result = await service.SearchSymbolsAsync("app");

        Assert.NotNull(result);
        Assert.Equal(2, result.Count);
        Assert.Equal(["AAPL", "MSFT"], result.Result.Select(r => r.Symbol));
        Assert.Equal("APPLE INC", result.Result.Single(r => r.Symbol == "AAPL").Description);
    }

    [Fact]
    public async Task SearchSymbolsAsync_WhenFinnhubReturnsAnErrorBody_DoesNotThrow()
    {
        // FinnHub error responses (e.g. bad/missing API key) omit "result" entirely,
        // which is exactly the shape the null-reference guard protects against.
        const string responseJson = """{ "error": "You don't have access to this resource." }""";
        var service = CreateService(responseJson);

        var result = await service.SearchSymbolsAsync("app");

        Assert.NotNull(result);
        Assert.Null(result.Result);
    }

    [Fact]
    public async Task GetQuoteAsync_ValidQuote_ReturnsParsedQuote()
    {
        const string responseJson = """{ "c": 150.5, "pc": 148.25, "t": 1767225600 }""";
        var service = CreateService(responseJson);

        var quote = await service.GetQuoteAsync("AAPL", default);

        Assert.Equal(new StockQuote(150.5m, 148.25m, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)), quote);
    }

    [Fact]
    public async Task GetCompanyNameAsync_WhenCalledAgain_UsesCachedName()
    {
        const string responseJson = """{ "name": "Apple Inc." }""";
        var handler = new StubHttpMessageHandler(responseJson);
        var service = CreateService(handler);

        var first = await service.GetCompanyNameAsync("AAPL", default);
        var second = await service.GetCompanyNameAsync("aapl", default);

        Assert.Equal("Apple Inc.", first);
        Assert.Equal("Apple Inc.", second);
        Assert.Equal(1, handler.RequestCount);
    }

    [Fact]
    public async Task GetCompanyNameAsync_WhenNameIsMissing_DoesNotCacheFailure()
    {
        const string responseJson = """{ "name": "" }""";
        var handler = new StubHttpMessageHandler(responseJson);
        var service = CreateService(handler);

        var first = await service.GetCompanyNameAsync("AAPL", default);
        var second = await service.GetCompanyNameAsync("AAPL", default);

        Assert.Null(first);
        Assert.Null(second);
        Assert.Equal(2, handler.RequestCount);
    }

    [Fact]
    public async Task GetCompanyNewsAsync_MoreThanTenArticles_ReturnsNewestTen()
    {
        var articles = Enumerable.Range(1, 12).Select(i => new NewsItem($"Headline {i}", "", "", "", i));
        var service = CreateService(JsonSerializer.Serialize(articles));

        var news = await service.GetCompanyNewsAsync("AAPL", default);

        Assert.Equal(Enumerable.Range(3, 10).Reverse().Select(i => (long)i), news.Select(n => n.Datetime));
    }

    [Fact]
    public async Task GetComparisonDataAsync_ValidSymbol_CombinesQuoteProfileAndMetrics()
    {
        var handler = new RoutingHttpMessageHandler(new Dictionary<string, string>
        {
            ["quote"] = """{ "c": 110, "pc": 100, "t": 1767225600 }""",
            ["stock/profile2"] = """
                {
                    "name": "Apple Inc",
                    "logo": "https://example.com/aapl.png",
                    "finnhubIndustry": "Technology",
                    "exchange": "NASDAQ NMS - GLOBAL MARKET",
                    "marketCapitalization": 3500000.5
                }
                """,
            ["stock/metric"] = """
                {
                    "metric": {
                        "52WeekHigh": 260.1,
                        "52WeekLow": 169.2,
                        "52WeekPriceReturnDaily": 12.5,
                        "peTTM": 35.2,
                        "epsTTM": 6.4,
                        "pbQuarterly": 52.3,
                        "dividendYieldIndicatedAnnual": 0.41,
                        "netProfitMarginTTM": 24.3,
                        "roeTTM": 151.9,
                        "revenueGrowthTTMYoy": 6.1,
                        "totalDebt/totalEquityQuarterly": 1.45,
                        "beta": 1.2,
                        "10DayAverageTradingVolume": 48.7
                    }
                }
                """,
        });
        var service = CreateService(handler);

        var data = await service.GetComparisonDataAsync("aapl", default);

        Assert.Equal(new StockComparisonData(
            Symbol: "AAPL",
            CompanyName: "Apple Inc",
            Logo: "https://example.com/aapl.png",
            Industry: "Technology",
            Exchange: "NASDAQ NMS - GLOBAL MARKET",
            Price: 110m,
            ChangePercent: 10m,
            MarketCapitalization: 3500000.5m,
            FiftyTwoWeekHigh: 260.1m,
            FiftyTwoWeekLow: 169.2m,
            FiftyTwoWeekReturn: 12.5m,
            PeRatio: 35.2m,
            Eps: 6.4m,
            PriceToBook: 52.3m,
            DividendYield: 0.41m,
            NetProfitMargin: 24.3m,
            ReturnOnEquity: 151.9m,
            RevenueGrowth: 6.1m,
            DebtToEquity: 1.45m,
            Beta: 1.2m,
            AverageVolume: 48.7m), data);
        Assert.All(handler.RequestedUris, uri => Assert.Contains("symbol=AAPL", uri));
    }

    [Fact]
    public async Task GetComparisonDataAsync_PreferredMetricMissing_FallsBackToAlternativeMetric()
    {
        var handler = new RoutingHttpMessageHandler(new Dictionary<string, string>
        {
            ["quote"] = """{ "c": 50, "pc": 50, "t": 1767225600 }""",
            ["stock/profile2"] = """{ "name": "Small Corp" }""",
            ["stock/metric"] = """
                {
                    "metric": {
                        "peTTM": null,
                        "peBasicExclExtraTTM": 18.4,
                        "marketCapitalization": 1250,
                        "beta": null
                    }
                }
                """,
        });
        var service = CreateService(handler);

        var data = await service.GetComparisonDataAsync("SMLL", default);

        Assert.NotNull(data);
        Assert.Equal(18.4m, data.PeRatio);
        Assert.Equal(1250m, data.MarketCapitalization);
        Assert.Null(data.Beta);
        Assert.Null(data.Logo);
    }

    [Fact]
    public async Task GetComparisonDataAsync_UnknownSymbol_ReturnsNull()
    {
        var handler = new RoutingHttpMessageHandler(new Dictionary<string, string>
        {
            ["quote"] = """{ "c": 0, "d": null, "dp": null, "pc": 0, "t": 0 }""",
            ["stock/profile2"] = "{}",
            ["stock/metric"] = """{ "metric": {}, "metricType": "all", "series": {}, "symbol": "NOPE" }""",
        });
        var service = CreateService(handler);

        var data = await service.GetComparisonDataAsync("NOPE", default);

        Assert.Null(data);
    }

    [Fact]
    public async Task GetComparisonDataAsync_WhenProfileHasName_CachesCompanyName()
    {
        var handler = new RoutingHttpMessageHandler(new Dictionary<string, string>
        {
            ["quote"] = """{ "c": 410, "pc": 400, "t": 1767225600 }""",
            ["stock/profile2"] = """{ "name": "Microsoft Corp" }""",
            ["stock/metric"] = """{ "metric": {} }""",
        });
        var cache = new CompanyNameCache();
        var service = CreateService(handler, cache);

        await service.GetComparisonDataAsync("MSFT", default);

        Assert.True(cache.TryGet("MSFT", out var cachedName));
        Assert.Equal("Microsoft Corp", cachedName);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task IsMarketOpenAsync_FinnhubReportsStatus_ReturnsIsOpenFlag(bool isOpen)
    {
        var handler = new StubHttpMessageHandler(JsonSerializer.Serialize(new { exchange = "US", isOpen }));
        var service = CreateService(handler);

        var result = await service.IsMarketOpenAsync(default);

        Assert.Equal(isOpen, result);
        Assert.Equal("https://finnhub.io/api/v1/stock/market-status?exchange=US", handler.LastRequestUri?.ToString());
    }

    [Fact]
    public async Task IsMarketOpenAsync_ErrorStatusCode_ReturnsFalse()
    {
        var service = CreateService(new StubHttpMessageHandler("""{ "isOpen": true }""", HttpStatusCode.TooManyRequests));

        Assert.False(await service.IsMarketOpenAsync(default));
    }

    [Theory]
    [InlineData("""{ "error": "You don't have access to this resource." }""")]
    [InlineData("""{ "isOpen": null }""")]
    [InlineData("""{ "isOpen": "true" }""")]
    [InlineData("not json")]
    public async Task IsMarketOpenAsync_UnusableResponseBody_ReturnsFalse(string responseBody)
    {
        var service = CreateService(responseBody);

        Assert.False(await service.IsMarketOpenAsync(default));
    }

    [Fact]
    public async Task IsMarketOpenAsync_NetworkFailure_ReturnsFalse()
    {
        var service = CreateService(new FailingHttpMessageHandler());

        Assert.False(await service.IsMarketOpenAsync(default));
    }

    [Fact]
    public async Task GetQuoteAsync_ErrorStatusCode_ReturnsNull()
    {
        var service = CreateService(new StubHttpMessageHandler("""{ "c": 150, "pc": 148 }""", HttpStatusCode.ServiceUnavailable));

        Assert.Null(await service.GetQuoteAsync("AAPL", default));
    }

    [Fact]
    public async Task GetQuoteAsync_MalformedJson_ReturnsNull()
    {
        var service = CreateService("not json");

        Assert.Null(await service.GetQuoteAsync("AAPL", default));
    }

    [Fact]
    public async Task GetQuoteAsync_NetworkFailure_ReturnsNull()
    {
        var service = CreateService(new FailingHttpMessageHandler());

        Assert.Null(await service.GetQuoteAsync("AAPL", default));
    }

    [Fact]
    public async Task GetQuoteAsync_MissingCurrentPrice_ReturnsNull()
    {
        var service = CreateService("""{ "pc": 148.25, "t": 1767225600 }""");

        Assert.Null(await service.GetQuoteAsync("AAPL", default));
    }

    [Fact]
    public async Task GetCurrentPriceAsync_ValidQuote_ReturnsCurrentPrice()
    {
        var service = CreateService("""{ "c": 150.5, "pc": 148.25, "t": 1767225600 }""");

        Assert.Equal(150.5m, await service.GetCurrentPriceAsync("AAPL", default));
    }

    [Fact]
    public async Task GetCurrentPriceAsync_ErrorStatusCode_ReturnsNull()
    {
        var service = CreateService(new StubHttpMessageHandler("{}", HttpStatusCode.TooManyRequests));

        Assert.Null(await service.GetCurrentPriceAsync("AAPL", default));
    }

    [Fact]
    public async Task GetCompanyNameAsync_ErrorStatusCode_ReturnsNull()
    {
        var service = CreateService(new StubHttpMessageHandler("""{ "name": "Apple Inc." }""", HttpStatusCode.ServiceUnavailable));

        Assert.Null(await service.GetCompanyNameAsync("AAPL", default));
    }

    [Fact]
    public async Task GetCompanyNameAsync_MalformedJson_ReturnsNull()
    {
        var service = CreateService("not json");

        Assert.Null(await service.GetCompanyNameAsync("AAPL", default));
    }

    [Fact]
    public async Task GetCompanyNameAsync_NetworkFailure_ReturnsNull()
    {
        var service = CreateService(new FailingHttpMessageHandler());

        Assert.Null(await service.GetCompanyNameAsync("AAPL", default));
    }

    [Fact]
    public async Task GetCompanyNewsAsync_ErrorStatusCode_ReturnsEmpty()
    {
        var service = CreateService(new StubHttpMessageHandler("[]", HttpStatusCode.ServiceUnavailable));

        Assert.Empty(await service.GetCompanyNewsAsync("AAPL", default));
    }

    [Fact]
    public async Task GetCompanyNewsAsync_MalformedJson_ReturnsEmpty()
    {
        var service = CreateService("not json");

        Assert.Empty(await service.GetCompanyNewsAsync("AAPL", default));
    }

    [Fact]
    public async Task GetComparisonDataAsync_ProfileAndMetricEndpointsFail_StillReturnsQuoteData()
    {
        var handler = new RoutingHttpMessageHandler(new Dictionary<string, string>
        {
            ["quote"] = """{ "c": 110, "pc": 100, "t": 1767225600 }""",
        });
        var service = CreateService(handler);

        var data = await service.GetComparisonDataAsync("AAPL", default);

        Assert.NotNull(data);
        Assert.Equal("AAPL", data.Symbol);
        Assert.Equal(110m, data.Price);
        Assert.Equal(10m, data.ChangePercent);
        Assert.Null(data.CompanyName);
        Assert.Null(data.MarketCapitalization);
    }

    [Fact]
    public async Task GetComparisonDataAsync_ProfileAndMetricMalformedJson_StillReturnsQuoteData()
    {
        var handler = new RoutingHttpMessageHandler(new Dictionary<string, string>
        {
            ["quote"] = """{ "c": 110, "pc": 100, "t": 1767225600 }""",
            ["stock/profile2"] = "not json",
            ["stock/metric"] = "not json",
        });
        var service = CreateService(handler);

        var data = await service.GetComparisonDataAsync("AAPL", default);

        Assert.NotNull(data);
        Assert.Equal(110m, data.Price);
        Assert.Null(data.CompanyName);
    }

    [Fact]
    public async Task GetComparisonDataAsync_NetworkFailure_ReturnsNull()
    {
        var service = CreateService(new FailingHttpMessageHandler());

        Assert.Null(await service.GetComparisonDataAsync("AAPL", default));
    }

    /// <summary>Answers each Finnhub endpoint (e.g. "stock/profile2") with its own JSON body.</summary>
    private sealed class RoutingHttpMessageHandler(IReadOnlyDictionary<string, string> responsesByPath) : HttpMessageHandler
    {
        public List<string> RequestedUris { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var uri = request.RequestUri!;
            lock (RequestedUris) // protection from race conditions
            {
                RequestedUris.Add(uri.ToString());
            }

            var path = uri.AbsolutePath.Replace("/api/v1/", "");
            var response = responsesByPath.TryGetValue(path, out var json)
                ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json) }
                : new HttpResponseMessage(HttpStatusCode.NotFound);
            return Task.FromResult(response);
        }
    }

    private sealed class StubHttpMessageHandler(string responseJson, HttpStatusCode statusCode = HttpStatusCode.OK)
        : HttpMessageHandler
    {
        public int RequestCount { get; private set; }

        public Uri? LastRequestUri { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            RequestCount++;
            LastRequestUri = request.RequestUri;
            var response = new HttpResponseMessage(statusCode)
            {
                Content = new StringContent(responseJson)
            };
            return Task.FromResult(response);
        }
    }

    /// <summary>Fails every request the way HttpClient does when Finnhub can't be reached.</summary>
    private sealed class FailingHttpMessageHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
            => Task.FromException<HttpResponseMessage>(new HttpRequestException("Connection refused"));
    }
    private static FinnhubGateway CreateService(string responseJson, ICompanyNameCache? cache = null)
        => CreateService(new StubHttpMessageHandler(responseJson), cache);

    private static FinnhubGateway CreateService(HttpMessageHandler handler, ICompanyNameCache? cache = null)
    {
        var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://finnhub.io/api/v1/")
        };
        return new FinnhubGateway(httpClient, cache ?? new CompanyNameCache());
    }
}
