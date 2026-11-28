using backend.Data.Repositories.Interfaces;
using backend.Dtos;
using backend.Exceptions;
using backend.Models;

namespace backend.Services;

public class PriceAlertService(IUnitOfWork uow)
{
    public async Task<IReadOnlyList<PriceAlertResult>> GetAlertsAsync(
        string username,
        string symbol,
        CancellationToken cancellationToken = default)
    {
        var user = await GetUserAsync(username, cancellationToken);
        var normalizedSymbol = NormalizeSymbol(symbol);
        return await GetAlertsAsync(user.Id, normalizedSymbol, cancellationToken);
    }

    public async Task<IReadOnlyList<PriceAlertResult>> CreateAsync(
        string username,
        PriceAlertRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await GetUserAsync(username, cancellationToken);
        var symbol = NormalizeSymbol(request.Symbol);

        if (request.TargetPrice <= 0)
        {
            throw new AppException(
                StatusCodes.Status400BadRequest,
                "Target price must be greater than zero.");
        }

        var alert = new PriceAlert
        {
            UserId = user.Id,
            Symbol = symbol,
            TargetPrice = request.TargetPrice,
            Condition = request.Direction,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        await uow.PriceAlerts.AddAsync(alert, cancellationToken);
        await uow.SaveChangesAsync(cancellationToken);

        return await GetAlertsAsync(user.Id, symbol, cancellationToken);
    }

    public async Task<IReadOnlyList<PriceAlertResult>> DeleteAsync(
        string username,
        int id,
        CancellationToken cancellationToken = default)
    {
        var user = await GetUserAsync(username, cancellationToken);
        var alert = await uow.PriceAlerts.GetByIdAsync(id, cancellationToken)
            ?? throw new AppException(StatusCodes.Status404NotFound, "Price alert was not found.");

        if (alert.UserId != user.Id)
        {
            throw new AppException(StatusCodes.Status404NotFound, "Price alert was not found.");
        }

        var symbol = alert.Symbol;
        uow.PriceAlerts.Remove(alert);
        await uow.SaveChangesAsync(cancellationToken);

        return await GetAlertsAsync(user.Id, symbol, cancellationToken);
    }

    private async Task<IReadOnlyList<PriceAlertResult>> GetAlertsAsync(
        int userId,
        string symbol,
        CancellationToken cancellationToken)
    {
        var alerts = await uow.PriceAlerts.GetByUserAndSymbolAsync(userId, symbol, cancellationToken);
        return alerts.Select(ToResult).ToList();
    }

    private async Task<User> GetUserAsync(string username, CancellationToken cancellationToken)
        => await uow.Users.GetByUsernameAsync(username, cancellationToken)
           ?? throw new AppException(StatusCodes.Status404NotFound, $"User '{username}' was not found.");

    private static string NormalizeSymbol(string? symbol)
    {
        var normalized = symbol?.Trim().ToUpperInvariant() ?? "";
        if (normalized.Length == 0)
        {
            throw new AppException(StatusCodes.Status400BadRequest, "A stock symbol is required.");
        }

        return normalized;
    }

    private static PriceAlertResult ToResult(PriceAlert alert)
        => new(alert.Id, alert.TargetPrice, alert.Condition, alert.CreatedAt, alert.TriggeredAt);
}
