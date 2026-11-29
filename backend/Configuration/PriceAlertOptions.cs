namespace backend.Configuration;

public sealed class PriceAlertOptions
{
    public const string SectionName = "PriceAlerts";

    public int CheckIntervalSeconds { get; set; } = 60;
}
