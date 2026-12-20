using backend.Data.Repositories.Implementations;
using backend.Enums;
using backend.Models;

namespace Backend.Tests.Repositories;

public class PriceAlertRepositoryTests
{
    private readonly InMemoryDatabase _database = new();
    private readonly User _alice = new() { Username = "alice", Email = "alice@example.com" };
    private readonly User _bob = new() { Username = "bob", Email = "bob@example.com" };

    [Fact]
    public async Task GetByUserAndSymbolAsync_MixedAlerts_ReturnsUsersAlertsForSymbolNewestFirst()
    {
        var older = Alert(_alice, "AAPL", new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc));
        var newer = Alert(_alice, "AAPL", new DateTime(2026, 12, 3, 0, 0, 0, DateTimeKind.Utc));
        await _database.SeedAsync(
            older,
            newer,
            Alert(_alice, "MSFT", new DateTime(2026, 12, 2, 0, 0, 0, DateTimeKind.Utc)),
            Alert(_bob, "AAPL", new DateTime(2026, 12, 2, 0, 0, 0, DateTimeKind.Utc)));

        await using var db = _database.CreateContext();
        var result = await new PriceAlertRepository(db).GetByUserAndSymbolAsync(_alice.Id, "AAPL");

        Assert.Equal([newer.Id, older.Id], result.Select(a => a.Id));
    }

    [Fact]
    public async Task GetActiveAsync_ActiveAndTriggeredAlerts_ReturnsOnlyActiveAlertsWithOwnerLoaded()
    {
        var active = Alert(_alice, "AAPL", new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc));
        var triggered = Alert(_bob, "AAPL", new DateTime(2026, 12, 2, 0, 0, 0, DateTimeKind.Utc));
        triggered.IsActive = false;
        triggered.TriggeredAt = new DateTime(2026, 12, 3, 0, 0, 0, DateTimeKind.Utc);
        await _database.SeedAsync(active, triggered);

        await using var db = _database.CreateContext();
        var result = await new PriceAlertRepository(db).GetActiveAsync();

        var alert = Assert.Single(result);
        Assert.Equal(active.Id, alert.Id);
        Assert.NotNull(alert.User);
        Assert.Equal("alice@example.com", alert.User.Email);
    }

    private static PriceAlert Alert(User user, string symbol, DateTime createdAt) => new()
    {
        User = user,
        Symbol = symbol,
        TargetPrice = 100m,
        Condition = AlertCondition.Above,
        CreatedAt = createdAt
    };
}
