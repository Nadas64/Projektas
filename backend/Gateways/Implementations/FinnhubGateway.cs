using System.Text.Json;
using backend.Caching.Interfaces;
using backend.Dtos;
using backend.Extensions;
using backend.Gateways.Interfaces;

namespace backend.Gateways.Implementations;

public class FinnhubGateway(HttpClient http, ICompanyNameCache companyNames) : IFinnhubGateway
{
    public async Task<StockQuote?> GetQuoteAsync(
        string symbol,
        CancellationToken cancellationToken)
    {
        try
        {
            using var response = await http.GetAsync($"quote?symbol={Uri.EscapeDataString(symbol)}", cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            await using var content = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var document = await JsonDocument.ParseAsync(content, cancellationToken: cancellationToken);
            var root = document.RootElement;
            if (root.TryGetProperty("c", out var currentElement)
                && currentElement.ValueKind == JsonValueKind.Number
                && currentElement.TryGetDecimal(out var current)
                && current > 0)
            {
                var previousClose =
                    root.TryGetProperty("pc", out var previousCloseElement)
                    && previousCloseElement.ValueKind == JsonValueKind.Number
                    && previousCloseElement.TryGetDecimal(out var pc)
                    && pc > 0
                        ? pc
                        : current;

                var updatedAt =
                    root.TryGetProperty("t", out var timeElement)
                    && timeElement.ValueKind == JsonValueKind.Number
                    && timeElement.TryGetInt64(out var unixSeconds)
                        ? DateTimeOffset.FromUnixTimeSeconds(unixSeconds).UtcDateTime
                        : DateTime.UtcNow;

                return new StockQuote(current, previousClose, updatedAt);
            }
        }
        catch (HttpRequestException)
        {
            return null;
        }
        catch (JsonException)
        {
            return null;
        }

        return null;
    }

    public async Task<decimal?> GetCurrentPriceAsync(
        string symbol,
        CancellationToken cancellationToken)
    {
        return (await GetQuoteAsync(symbol, cancellationToken))?.Current;
    }

    public async Task<string?> GetCompanyNameAsync(
        string symbol,
        CancellationToken cancellationToken)
    {
        if (companyNames.TryGet(symbol, out var cachedName))
        {
            return cachedName;
        }

        var companyName = await FetchCompanyNameAsync(symbol, cancellationToken);
        if (companyName is not null)
        {
            companyNames.TryAdd(symbol, companyName);
        }

        return companyName;
    }

    private async Task<string?> FetchCompanyNameAsync(
        string symbol,
        CancellationToken cancellationToken)
    {
        try
        {
            using var response = await http.GetAsync($"stock/profile2?symbol={Uri.EscapeDataString(symbol)}", cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            await using var content = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var document = await JsonDocument.ParseAsync(content, cancellationToken: cancellationToken);
            if (document.RootElement.TryGetProperty("name", out var name)
                && name.ValueKind == JsonValueKind.String
                && !string.IsNullOrWhiteSpace(name.GetString()))
            {
                return name.GetString();
            }
        }
        catch (HttpRequestException)
        {
            return null;
        }
        catch (JsonException)
        {
            return null;
        }

        return null;
    }

    public async Task<bool> IsMarketOpenAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var response = await http.GetAsync("stock/market-status?exchange=US", cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return false;
            }

            await using var content = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var document = await JsonDocument.ParseAsync(content, cancellationToken: cancellationToken);
            if (document.RootElement.TryGetProperty("isOpen", out var isOpen)
                && (isOpen.ValueKind == JsonValueKind.True || isOpen.ValueKind == JsonValueKind.False))
            {
                return isOpen.GetBoolean();
            }
        }
        catch (HttpRequestException)
        {
            return false;
        }
        catch (JsonException)
        {
            return false;
        }

        return false;
    }

    public async Task<SymbolSearchResponse?> SearchSymbolsAsync(string query)
    {
        var response = await http.GetAsync($"search?q={query}&exchange=US");
        var json = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<SymbolSearchResponse>(json);
        if (result?.Result is null)
        {
            return result;
        }

        var deduped = result.Result
            .GroupBy(r => r.Symbol)
            .Select(g => g.MinBy(r => r.Description.Length)!)
            .ToList();

        return new SymbolSearchResponse(deduped.Count, deduped);
    }

    public async Task<IReadOnlyList<NewsItem>> GetCompanyNewsAsync(
        string symbol,
        CancellationToken cancellationToken)
    {
        var to = DateTime.UtcNow;
        var from = to.AddDays(-7);
        try
        {
            var news = await http.GetFromJsonAsync<List<NewsItem>>(
                $"company-news?symbol={Uri.EscapeDataString(symbol)}&from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}",
                cancellationToken);

            return news?.OrderByDescending(n => n.Datetime).Take(10).ToList() ?? [];
        }
        catch (HttpRequestException)
        {
            return [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    public async Task<StockComparisonData?> GetComparisonDataAsync(
        string symbol,
        CancellationToken cancellationToken)
    {
        var ticker = symbol.Trim().ToUpperInvariant();
        var escaped = Uri.EscapeDataString(ticker);

        var quoteTask = GetQuoteAsync(ticker, cancellationToken);
        var profileTask = GetJsonObjectAsync($"stock/profile2?symbol={escaped}", cancellationToken);
        var metricsTask = GetJsonObjectAsync($"stock/metric?symbol={escaped}&metric=all", cancellationToken);
        await Task.WhenAll(quoteTask, profileTask, metricsTask);

        var quote = await quoteTask;
        var profile = await profileTask;
        var metrics = await metricsTask is { } metricsRoot
            && metricsRoot.TryGetProperty("metric", out var metric)
            && metric.ValueKind == JsonValueKind.Object
                ? metric
                : (JsonElement?)null;

        var companyName = GetString(profile, "name");
        if (quote is null && companyName is null)
        {
            // Finnhub answers unknown symbols with an empty profile and a zero quote.
            return null;
        }

        if (companyName is not null)
        {
            companyNames.TryAdd(ticker, companyName);
        }

        return new StockComparisonData(
            Symbol: ticker,
            CompanyName: companyName,
            Logo: GetString(profile, "logo"),
            Industry: GetString(profile, "finnhubIndustry"),
            Exchange: GetString(profile, "exchange"),
            Price: quote?.Current,
            ChangePercent: quote is null ? null : (quote.Current - quote.PreviousClose).PercentOf(quote.PreviousClose),
            MarketCapitalization: GetDecimal(profile, "marketCapitalization") ?? GetDecimal(metrics, "marketCapitalization"),
            FiftyTwoWeekHigh: GetDecimal(metrics, "52WeekHigh"),
            FiftyTwoWeekLow: GetDecimal(metrics, "52WeekLow"),
            FiftyTwoWeekReturn: GetDecimal(metrics, "52WeekPriceReturnDaily"),
            PeRatio: GetDecimal(metrics, "peTTM", "peBasicExclExtraTTM", "peNormalizedAnnual"),
            Eps: GetDecimal(metrics, "epsTTM", "epsBasicExclExtraItemsTTM", "epsAnnual"),
            PriceToBook: GetDecimal(metrics, "pbQuarterly", "pbAnnual"),
            DividendYield: GetDecimal(metrics, "dividendYieldIndicatedAnnual", "currentDividendYieldTTM"),
            NetProfitMargin: GetDecimal(metrics, "netProfitMarginTTM", "netProfitMarginAnnual"),
            ReturnOnEquity: GetDecimal(metrics, "roeTTM", "roeRfy"),
            RevenueGrowth: GetDecimal(metrics, "revenueGrowthTTMYoy", "revenueGrowthQuarterlyYoy"),
            DebtToEquity: GetDecimal(metrics, "totalDebt/totalEquityQuarterly", "totalDebt/totalEquityAnnual"),
            Beta: GetDecimal(metrics, "beta"),
            AverageVolume: GetDecimal(metrics, "10DayAverageTradingVolume"));
    }

    /// <summary>Fetches a Finnhub endpoint that answers with a JSON object, or null if the call fails.</summary>
    private async Task<JsonElement?> GetJsonObjectAsync(
        string requestUri,
        CancellationToken cancellationToken)
    {
        try
        {
            using var response = await http.GetAsync(requestUri, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            await using var content = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var document = await JsonDocument.ParseAsync(content, cancellationToken: cancellationToken);
            return document.RootElement.ValueKind == JsonValueKind.Object
                ? document.RootElement.Clone()
                : null;
        }
        catch (HttpRequestException)
        {
            return null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? GetString(JsonElement? element, string property)
        => element is { } obj
            && obj.TryGetProperty(property, out var value)
            && value.ValueKind == JsonValueKind.String
            && !string.IsNullOrWhiteSpace(value.GetString())
                ? value.GetString()
                : null;

    /// <summary>Returns the first of <paramref name="properties"/> that holds a number.</summary>
    private static decimal? GetDecimal(JsonElement? element, params string[] properties)
    {
        if (element is not { } obj)
        {
            return null;
        }

        foreach (var property in properties)
        {
            if (obj.TryGetProperty(property, out var value)
                && value.ValueKind == JsonValueKind.Number
                && value.TryGetDecimal(out var number))
            {
                return number;
            }
        }

        return null;
    }
}
