using backend.Enums;

namespace backend.Models;

public class PriceAlert
{
    public int Id { get; set; }

    public string UserId { get; set; } = null!;

    public string Symbol { get; set; } = null!;

    public decimal TargetPrice { get; set; }

    public AlertCondition Condition { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime? TriggeredAt { get; set; }
}
