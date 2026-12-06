using backend.Comparers;
using backend.Dtos;

namespace Backend.Tests.Comparers;

public class HoldingValueComparerTests
{
    private readonly HoldingValueComparer _comparer = new();

    [Fact]
    public void Compare_DifferentCurrentValues_OrdersHighestValueFirst()
    {
        var holdings = new List<HoldingResponse>
        {
            Holding("AAPL", 500m),
            Holding("MSFT", 1_500m),
            Holding("TSLA", 1_000m),
        };

        holdings.Sort(_comparer);

        Assert.Equal(["MSFT", "TSLA", "AAPL"], holdings.Select(h => h.Symbol));
    }

    [Fact]
    public void Compare_EqualCurrentValues_OrdersBySymbolAlphabetically()
    {
        var holdings = new List<HoldingResponse>
        {
            Holding("TSLA", 1_000m),
            Holding("AAPL", 1_000m),
            Holding("MSFT", 1_000m),
        };

        holdings.Sort(_comparer);

        Assert.Equal(["AAPL", "MSFT", "TSLA"], holdings.Select(h => h.Symbol));
    }

    [Fact]
    public void Compare_NullHolding_SortsNullAfterHoldings()
    {
        var holding = Holding("AAPL", 0m);

        Assert.True(_comparer.Compare(null, holding) > 0);
        Assert.True(_comparer.Compare(holding, null) < 0);
        Assert.Equal(0, _comparer.Compare(null, null));
    }

    private static HoldingResponse Holding(string symbol, decimal currentValue) =>
        new(symbol, symbol, Quantity: 1, AverageBuyPrice: 0m, currentValue, GainPercent: 0m, GainDollars: 0m);
}
