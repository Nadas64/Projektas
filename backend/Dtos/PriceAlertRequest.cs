using backend.Enums;

namespace backend.Dtos;

public sealed record PriceAlertRequest(
    string Symbol,
    decimal TargetPrice,
    AlertCondition Direction);
