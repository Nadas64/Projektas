using backend.Enums;

namespace backend.Dtos;

public sealed record PriceAlertResult(
    int Id,
    decimal TargetPrice,
    AlertCondition Direction,
    DateTime CreatedAt,
    DateTime? TriggeredAt);
