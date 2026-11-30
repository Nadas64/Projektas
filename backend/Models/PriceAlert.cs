using backend.Enums;
using backend.Interfaces;

namespace backend.Models;

public class PriceAlert : IEntity
{
    public int Id { get; set; }

    public int UserId { get; set; }
    public User User { get; set; } = null!;

    public string Symbol { get; set; } = null!;

    public decimal TargetPrice { get; set; }

    public AlertCondition Condition { get; set; }

    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? TriggeredAt { get; set; }
}
