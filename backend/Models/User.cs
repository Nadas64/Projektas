using backend.Interfaces;

namespace backend.Models;

public class User : IEntity
{
    public int Id { get; set; }
    public string Username { get; set; } = "";
    public string? Email { get; set; }
    public string HashedPassword { get; set; } = "";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Portfolio Portfolio { get; set; } = null!;

    public ICollection<WatchlistItem> WatchlistItems { get; set; } = [];
    public ICollection<PriceAlert> PriceAlerts { get; set; } = [];
}
