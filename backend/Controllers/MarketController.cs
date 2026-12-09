using backend.Dtos;
using backend.Gateways.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers;

[ApiController]
[Route("api")]
public class MarketController(IFinnhubGateway finnhub) : ControllerBase
{
    /// <summary>
    /// returns the quote: current price, previous close, time
    /// </summary>
    /// <param name="symbol">stock ticker</param>
    [HttpGet("quote/{symbol}")]
    public async Task<ActionResult<StockQuote?>> GetQuote(
        string symbol,
        CancellationToken cancellationToken)
    {
        return Ok(await finnhub.GetQuoteAsync(symbol, cancellationToken));
    }

    /// <summary>
    /// searches US-limited stocks by name or symbol
    /// </summary>
    /// <param name="query">company name or symbol</param>
    /// <response code="200">list of matching stocks</response>
    /// <response code="400">error: "The query field is required."</response>
    [HttpGet("symbol/search")]
    public async Task<IActionResult> Search([FromQuery] string query)
    {
        return Ok(await finnhub.SearchSymbolsAsync(query));
    }

    /// <summary>
    /// returns up to 10 latest company news from the last 7 days
    /// </summary>
    /// <param name="symbol">stock ticker</param>
    [HttpGet("news/{symbol}")]
    public async Task<ActionResult<IReadOnlyList<NewsItem>>> GetNews(
        string symbol,
        CancellationToken cancellationToken)
    {
        return Ok(await finnhub.GetCompanyNewsAsync(symbol, cancellationToken));
    }

    /// <summary>
    /// returns the key figures used to compare one stock against another:
    /// price, valuation, profitability and risk metrics
    /// </summary>
    /// <param name="symbol">stock ticker</param>
    /// <response code="200">comparison data for the stock</response>
    /// <response code="404">Finnhub knows nothing about the symbol</response>
    [HttpGet("compare/{symbol}")]
    public async Task<ActionResult<StockComparisonData>> GetComparisonData(
        string symbol,
        CancellationToken cancellationToken)
    {
        var data = await finnhub.GetComparisonDataAsync(symbol, cancellationToken);
        return data is null ? NotFound() : Ok(data);
    }
}
