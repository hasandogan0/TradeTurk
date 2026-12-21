namespace TRadeTurk.Application.Common;

/// <summary>A chart range offered to clients, mapped to the provider's range and candle interval.</summary>
public sealed record StockHistoryRange(string Code, string ProviderRange, string ProviderInterval)
{
    public static readonly IReadOnlyList<StockHistoryRange> All = new[]
    {
        new StockHistoryRange("1D", "1d", "5m"),
        new StockHistoryRange("1W", "5d", "30m"),
        new StockHistoryRange("1M", "1mo", "1d"),
        new StockHistoryRange("6M", "6mo", "1d"),
        new StockHistoryRange("1Y", "1y", "1d"),
        new StockHistoryRange("5Y", "5y", "1wk")
    };

    public static StockHistoryRange? Find(string? code) =>
        All.FirstOrDefault(r => string.Equals(r.Code, code?.Trim(), StringComparison.OrdinalIgnoreCase));
}
