using backend.Data.Repositories.Implementations;
using backend.Enums;
using backend.Models;

namespace Backend.Tests.Repositories;

public class TransactionRepositoryTests
{
    private readonly InMemoryDatabase _database = new();

    [Fact]
    public async Task GetByPortfolioAsync_TradesInTwoPortfolios_ReturnsPortfolioTradesNewestFirstWithStock()
    {
        var aapl = new Stock { Symbol = "AAPL", CompanyName = "Apple Inc" };
        var msft = new Stock { Symbol = "MSFT", CompanyName = "Microsoft Corp" };
        var alice = new Portfolio { User = new User { Username = "alice" } };
        var bob = new Portfolio { User = new User { Username = "bob" } };
        var firstBuy = Trade(alice, aapl, TradeType.Buy, new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc));
        var laterSell = Trade(alice, msft, TradeType.Sell, new DateTime(2026, 12, 3, 0, 0, 0, DateTimeKind.Utc));
        await _database.SeedAsync(
            firstBuy,
            laterSell,
            Trade(bob, aapl, TradeType.Buy, new DateTime(2026, 12, 2, 0, 0, 0, DateTimeKind.Utc)));

        await using var db = _database.CreateContext();
        var result = await new TransactionRepository(db).GetByPortfolioAsync(alice.Id);

        Assert.Equal([laterSell.Id, firstBuy.Id], result.Select(t => t.Id));
        Assert.All(result, t => Assert.NotNull(t.Stock));
        Assert.Equal(["MSFT", "AAPL"], result.Select(t => t.Stock.Symbol));
    }

    private static Transaction Trade(Portfolio portfolio, Stock stock, TradeType type, DateTime createdAt) => new()
    {
        Portfolio = portfolio,
        Stock = stock,
        Type = type,
        Quantity = 1,
        Price = 100m,
        CreatedAt = createdAt
    };
}
