using backend.Dtos;
using backend.Extensions;
using backend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers;

[ApiController]
[Route("api")]
[Authorize]
public class PortfolioController(PortfolioService portfolioService) : ControllerBase
{
    /// <summary>
    /// returns info about the portfolio: cash, holdings (with current prices), today's gains, total gains
    /// </summary>
    /// <response code="200">the portfolio with current data</response>
    [HttpGet("portfolio")]
    public async Task<ActionResult<PortfolioResponse>> GetPortfolio(CancellationToken cancellationToken)
    {
        var username = User.GetUsername();
        return Ok(await portfolioService.GetPortfolioResponseAsync(username, cancellationToken));
    }

    /// <summary>
    /// buys/sells shares at current market price
    /// </summary>
    /// <param name="request">symbol, trade type, quantity</param>
    /// <response code="200">trade successful, the updated portfolio is returned</response>
    /// <response code="400">
    /// errors: "Quantity must be greater than zero.", "A stock symbol is required.",
    /// "Insufficient money for this purchase.", "Not enough shares are available to sell.",
    /// or a validation error for an invalid request body.
    /// </response>
    /// <response code="404">errors: "Portfolio record was not found.", "Stock record for this holding was not found."</response>
    /// <response code="502">error: "Could not retrieve a current price for this stock."</response>
    [HttpPost("trade")]
    public async Task<ActionResult<PortfolioResponse>> Trade(
        [FromBody] TradeRequest request,
        CancellationToken cancellationToken)
    {
        var username = User.GetUsername();
        return Ok(await portfolioService.TradeAsync(username, request, cancellationToken));
    }

    /// <summary>
    /// returns every buy and sell made by the user, newest first
    /// </summary>
    /// <response code="200">trade history ordered by date, newest first</response>
    [HttpGet("portfolio/trades")]
    public async Task<ActionResult<IReadOnlyList<TradeHistoryItem>>> GetTradeHistory(
        CancellationToken cancellationToken)
    {
        var username = User.GetUsername();
        return Ok(await portfolioService.GetTradeHistoryAsync(username, cancellationToken));
    }

    /// <summary>
    /// returns leaderboard sorted by highest total value
    /// </summary>
    /// <response code="200">returns leaderboard sorted by highest total value</response>
    [AllowAnonymous]
    [HttpGet("leaderboard")]
    public async Task<ActionResult<IReadOnlyList<LeaderboardItem>>> GetLeaderboard(
        CancellationToken cancellationToken)
    {
        return Ok(await portfolioService.GetLeaderboardAsync(cancellationToken));
    }

    /// <summary>
    /// returns portfolio value history rebuilt from transactions
    /// one point per hour
    /// </summary>
    /// <response code="200">history points ordered by date</response>
    [HttpGet("portfolio/history")]
    public async Task<ActionResult<IReadOnlyList<PortfolioHistoryPoint>>> GetHistory(
        CancellationToken cancellationToken)
    {
        var username = User.GetUsername();
        return Ok(await portfolioService.GetHistoryAsync(username, cancellationToken));
    }
}
