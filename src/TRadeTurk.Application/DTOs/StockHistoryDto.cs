namespace TRadeTurk.Application.DTOs;

public class StockHistoryDto
{
    public string Symbol { get; set; } = string.Empty;
    public string Currency { get; set; } = string.Empty;
    public string Range { get; set; } = string.Empty;
    /// <summary>Close of the last session before the range starts; the baseline for the change over the range.</summary>
    public decimal? PreviousClose { get; set; }
    public decimal? FiftyTwoWeekHigh { get; set; }
    public decimal? FiftyTwoWeekLow { get; set; }
    /// <summary>Oldest first. Empty when the provider has no data.</summary>
    public List<StockHistoryPointDto> Points { get; set; } = new();
}

public class StockHistoryPointDto
{
    public DateTime TimeUtc { get; set; }
    public decimal Close { get; set; }
}
