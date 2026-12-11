namespace backend.Dtos;

/// <summary>
/// Key figures for one stock, shown side by side on the compare stocks page.
/// Every figure is optional because Finnhub does not report all metrics for every company.
/// </summary>
/// <param name="MarketCapitalization">in millions of USD</param>
/// <param name="ChangePercent">today's change against the previous close, in percent</param>
/// <param name="FiftyTwoWeekReturn">price return over the last 52 weeks, in percent</param>
/// <param name="DividendYield">indicated annual dividend yield, in percent</param>
/// <param name="NetProfitMargin">trailing twelve months, in percent</param>
/// <param name="ReturnOnEquity">trailing twelve months, in percent</param>
/// <param name="RevenueGrowth">trailing twelve months year over year, in percent</param>
/// <param name="AverageVolume">10 day average trading volume, in millions of shares</param>
public sealed record StockComparisonData(
    string Symbol,
    string? CompanyName,
    string? Logo,
    string? Industry,
    string? Exchange,
    decimal? Price,
    decimal? ChangePercent,
    decimal? MarketCapitalization,
    decimal? FiftyTwoWeekHigh,
    decimal? FiftyTwoWeekLow,
    decimal? FiftyTwoWeekReturn,
    decimal? PeRatio,
    decimal? Eps,
    decimal? PriceToBook,
    decimal? DividendYield,
    decimal? NetProfitMargin,
    decimal? ReturnOnEquity,
    decimal? RevenueGrowth,
    decimal? DebtToEquity,
    decimal? Beta,
    decimal? AverageVolume);
