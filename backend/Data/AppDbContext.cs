using backend.Enums;
using backend.Models;
using Microsoft.EntityFrameworkCore;

namespace backend.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Stock> Stocks => Set<Stock>();
    public DbSet<Portfolio> Portfolios => Set<Portfolio>();
    public DbSet<Holding> Holdings => Set<Holding>();
    public DbSet<Transaction> Transactions => Set<Transaction>();
    public DbSet<WatchlistItem> Watchlists => Set<WatchlistItem>();
    public DbSet<PriceAlert> PriceAlerts => Set<PriceAlert>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>()
            .HasIndex(u => u.Username)
            .IsUnique();

        modelBuilder.Entity<Stock>()
            .HasIndex(s => s.Symbol)
            .IsUnique();

        modelBuilder.Entity<User>()
            .HasOne(u => u.Portfolio)
            .WithOne(p => p.User)
            .HasForeignKey<Portfolio>(p => p.UserId);

        modelBuilder.Entity<Holding>()
            .HasIndex(h => new { h.PortfolioId, h.StockId })
            .IsUnique();

        modelBuilder.Entity<WatchlistItem>()
            .HasIndex(w => new { w.UserId, w.StockId })
            .IsUnique();

        modelBuilder.Entity<Transaction>()
            .Property(t => t.Type)
            .HasConversion(
                v => v.ToString().ToUpperInvariant(),
                v => Enum.Parse<TradeType>(v, true));
        modelBuilder.Entity<PriceAlert>()
            .HasIndex(a => new { a.UserId, a.Symbol });

        modelBuilder.Entity<PriceAlert>()
            .HasIndex(a => a.IsActive);

        modelBuilder.Entity<User>()
            .HasIndex(u => u.Email)
            .IsUnique();
    }
}
