using backend.Data;
using backend.Data.Repositories.Implementations;
using backend.Data.Repositories.Interfaces;
using backend.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using NSubstitute;

namespace Backend.Tests.Repositories;

public class UnitOfWorkTests
{
    private readonly DbContextOptions<AppDbContext> _options = new DbContextOptionsBuilder<AppDbContext>()
        .UseInMemoryDatabase($"unit-of-work-tests-{Guid.NewGuid():N}")
        .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
        .Options;
    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly IPortfolioRepository _portfolios = Substitute.For<IPortfolioRepository>();
    private readonly IStockRepository _stocks = Substitute.For<IStockRepository>();
    private readonly IHoldingRepository _holdings = Substitute.For<IHoldingRepository>();
    private readonly ITransactionRepository _transactions = Substitute.For<ITransactionRepository>();
    private readonly IWatchlistRepository _watchlist = Substitute.For<IWatchlistRepository>();
    private readonly IPriceAlertRepository _priceAlerts = Substitute.For<IPriceAlertRepository>();

    private AppDbContext CreateContext() => new(_options);

    private UnitOfWork CreateUnitOfWork(AppDbContext db)
        => new(db, _users, _portfolios, _stocks, _holdings, _transactions, _watchlist, _priceAlerts);

    [Fact]
    public void Constructor_ExposesAllRepositories()
    {
        using var db = CreateContext();

        var uow = CreateUnitOfWork(db);

        Assert.Same(_users, uow.Users);
        Assert.Same(_portfolios, uow.Portfolios);
        Assert.Same(_stocks, uow.Stocks);
        Assert.Same(_holdings, uow.Holdings);
        Assert.Same(_transactions, uow.Transactions);
        Assert.Same(_watchlist, uow.Watchlist);
        Assert.Same(_priceAlerts, uow.PriceAlerts);
    }

    [Fact]
    public async Task SaveChangesAsync_PersistsTrackedChanges()
    {
        await using var db = CreateContext();
        var uow = CreateUnitOfWork(db);
        db.Stocks.Add(new Stock { Symbol = "AAPL", CompanyName = "Apple Inc." });

        var saved = await uow.SaveChangesAsync();

        Assert.Equal(1, saved);
        await using var verificationDb = CreateContext();
        var stock = await verificationDb.Stocks.SingleAsync();
        Assert.Equal("AAPL", stock.Symbol);
    }

    [Fact]
    public async Task BeginTransactionAsync_WithoutActiveTransaction_StartsTransaction()
    {
        await using var db = CreateContext();
        await using var uow = CreateUnitOfWork(db);

        await uow.BeginTransactionAsync();
        await uow.CommitAsync();
    }

    [Fact]
    public async Task BeginTransactionAsync_WhenTransactionAlreadyActive_Throws()
    {
        await using var db = CreateContext();
        await using var uow = CreateUnitOfWork(db);
        await uow.BeginTransactionAsync();

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => uow.BeginTransactionAsync());

        Assert.Contains("already in progress", ex.Message);
        await uow.RollbackAsync();
    }

    [Fact]
    public async Task CommitAsync_WithoutActiveTransaction_Throws()
    {
        await using var db = CreateContext();
        await using var uow = CreateUnitOfWork(db);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => uow.CommitAsync());

        Assert.Contains("no transaction", ex.Message);
    }

    [Fact]
    public async Task CommitAsync_ActiveTransaction_CommitsAndAllowsNextTransaction()
    {
        await using var db = CreateContext();
        await using var uow = CreateUnitOfWork(db);
        await uow.BeginTransactionAsync();

        await uow.CommitAsync();
        await uow.BeginTransactionAsync();
        await uow.CommitAsync();
    }

    [Fact]
    public async Task RollbackAsync_WithoutActiveTransaction_IsNoOp()
    {
        await using var db = CreateContext();
        await using var uow = CreateUnitOfWork(db);

        await uow.RollbackAsync();

        Assert.Throws<InvalidOperationException>(() => uow.CommitAsync().GetAwaiter().GetResult());
    }

    [Fact]
    public async Task RollbackAsync_ActiveTransaction_RollsBackAndClearsTransaction()
    {
        await using var db = CreateContext();
        await using var uow = CreateUnitOfWork(db);
        await uow.BeginTransactionAsync();

        await uow.RollbackAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() => uow.CommitAsync());
        await uow.BeginTransactionAsync();
        await uow.CommitAsync();
    }

    [Fact]
    public async Task DisposeAsync_WithoutActiveTransaction_IsNoOp()
    {
        await using var db = CreateContext();
        var uow = CreateUnitOfWork(db);

        await uow.DisposeAsync();
        await uow.DisposeAsync();
    }

    [Fact]
    public async Task DisposeAsync_WithActiveTransaction_RollsBackAndClearsTransaction()
    {
        await using var db = CreateContext();
        var uow = CreateUnitOfWork(db);
        await uow.BeginTransactionAsync();

        await uow.DisposeAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() => uow.CommitAsync());
    }
}
