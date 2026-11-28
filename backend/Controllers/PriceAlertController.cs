using backend.Dtos;
using backend.Extensions;
using backend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers;

[ApiController]
[Route("api/pricealert")]
[Authorize]
public class PriceAlertController(PriceAlertService priceAlertService) : ControllerBase
{
    /// <summary>
    /// returns the user's price alerts for a symbol
    /// </summary>
    /// <param name="symbol">stock ticker</param>
    /// <response code="200">alerts for the symbol, newest first</response>
    /// <response code="400">error: "A stock symbol is required."</response>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PriceAlertResult>>> GetAlerts(
        [FromQuery] string symbol,
        CancellationToken cancellationToken)
    {
        var username = User.GetUsername();
        return Ok(await priceAlertService.GetAlertsAsync(username, symbol, cancellationToken));
    }

    /// <summary>
    /// creates a price alert for the current user
    /// </summary>
    /// <param name="request">symbol, target price, direction</param>
    /// <response code="200">alert created, the updated list for the symbol is returned</response>
    /// <response code="400">errors: "A stock symbol is required.", "Target price must be greater than zero."</response>
    [HttpPost]
    public async Task<ActionResult<IReadOnlyList<PriceAlertResult>>> CreateAlert(
        [FromBody] PriceAlertRequest request,
        CancellationToken cancellationToken)
    {
        var username = User.GetUsername();
        return Ok(await priceAlertService.CreateAsync(username, request, cancellationToken));
    }

    /// <summary>
    /// deletes one of the current user's price alerts
    /// </summary>
    /// <param name="id">alert id</param>
    /// <response code="200">alert deleted, the updated list for the symbol is returned</response>
    /// <response code="404">error: "Price alert was not found."</response>
    [HttpDelete("{id:int}")]
    public async Task<ActionResult<IReadOnlyList<PriceAlertResult>>> DeleteAlert(
        int id,
        CancellationToken cancellationToken)
    {
        var username = User.GetUsername();
        return Ok(await priceAlertService.DeleteAsync(username, id, cancellationToken));
    }
}
