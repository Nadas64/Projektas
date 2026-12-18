using backend.Data.Repositories.Implementations;
using backend.Models;

namespace Backend.Tests.Repositories;

public class WatchlistRepositoryTests
{
    private readonly InMemoryDatabase _database = new();
    private readonly User _alice = new() { Username = "alice" };
    private readonly User _bob = new() { Username = "bob" };

    [Fact]
    public async Task GetByUserAsync_ItemsAddedOutOfOrder_ReturnsUsersItemsSortedBySymbol()
    {
        await _database.SeedAsync(
            Item(_alice, "TSLA"),
            Item(_alice, "AAPL"),
            Item(_alice, "MSFT"),
            Item(_bob, "AMZN"));

        await using var db = _database.CreateContext();
        var result = await new WatchlistRepository(db).GetByUserAsync(_alice.Id);

        Assert.All(result, w => Assert.NotNull(w.Stock));
        Assert.Equal(["AAPL", "MSFT", "TSLA"], result.Select(w => w.Stock.Symbol));
    }

    [Fact]
    public async Task GetByUserAndSymbolAsync_SymbolOnlyInOtherUsersWatchlist_ReturnsNull()
    {
        await _database.SeedAsync(Item(_alice, "MSFT"), Item(_bob, "AAPL"));

        await using var db = _database.CreateContext();
        var result = await new WatchlistRepository(db).GetByUserAndSymbolAsync(_alice.Id, "AAPL");

        Assert.Null(result);
    }

    private static WatchlistItem Item(User user, string symbol) => new()
    {
        User = user,
        Stock = new Stock { Symbol = symbol, CompanyName = symbol }
    };
}
