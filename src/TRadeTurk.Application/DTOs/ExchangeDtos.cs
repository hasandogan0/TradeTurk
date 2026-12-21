namespace TRadeTurk.Application.DTOs;

public class ExchangeDto
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public string Currency { get; set; } = string.Empty;
    public int SymbolCount { get; set; }
    public bool SupportsTrading { get; set; }
}

public class StockQuoteDto
{
    public string Symbol { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Currency { get; set; } = string.Empty;
    /// <summary>Symbol to send to the trade endpoints (BIST symbols carry the .IS suffix).</summary>
    public string TradingSymbol { get; set; } = string.Empty;
    public decimal Price { get; set; }
    /// <summary>Price converted to USDT, the wallet currency. 0 when the exchange rate is unavailable.</summary>
    public decimal PriceUsdt { get; set; }
    public decimal ChangePercent { get; set; }
    public decimal High { get; set; }
    public decimal Low { get; set; }
    public decimal Volume { get; set; }
    public DateTime RetrievedAtUtc { get; set; } = DateTime.UtcNow;
}
