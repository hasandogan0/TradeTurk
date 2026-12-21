using TRadeTurk.Application.DTOs;

namespace TRadeTurk.Application.Common;

public sealed record ExchangeDefinition(
    string Code,
    string Name,
    string Country,
    string Currency,
    string ProviderSuffix,
    bool SupportsTrading,
    IReadOnlyList<string> Symbols)
{
    public string ToProviderSymbol(string symbol) => symbol + ProviderSuffix;

    /// <summary>The symbol stored on assets and transactions; for BIST it carries the .IS suffix so it never collides with other exchanges.</summary>
    public string ToTradingSymbol(string symbol) => ToProviderSymbol(symbol);
}

public static class ExchangeCatalog
{
    public const string Crypto = "CRYPTO";
    public const string Bist = "BIST";

    public static readonly IReadOnlyList<ExchangeDefinition> All = new[]
    {
        new ExchangeDefinition(Crypto, "Kripto (Binance)", "Global", "USDT", string.Empty, true, MarketSymbols.Supported.ToArray()),
        new ExchangeDefinition(Bist, "Borsa İstanbul", "Türkiye", "TRY", ".IS", true, new[]
        {
            "THYAO", "GARAN", "AKBNK", "ISCTR", "YKBNK", "VAKBN", "HALKB", "ASELS", "BIMAS", "MGROS",
            "EREGL", "KRDMD", "KCHOL", "SAHOL", "SISE", "TUPRS", "PETKM", "FROTO", "TOASO", "ARCLK",
            "PGSUS", "TAVHL", "TCELL", "TTKOM", "EKGYO", "SASA", "HEKTS", "ENKAI", "ODAS", "MAVI"
        }),
        new ExchangeDefinition("NASDAQ", "NASDAQ", "ABD", "USD", string.Empty, true, new[]
        {
            "AAPL", "MSFT", "NVDA", "AMZN", "GOOGL", "META", "TSLA", "AVGO", "NFLX", "AMD"
        }),
        new ExchangeDefinition("NYSE", "New York Stock Exchange", "ABD", "USD", string.Empty, true, new[]
        {
            "JPM", "V", "WMT", "XOM", "JNJ", "KO", "DIS", "BA", "NKE", "PG"
        })
    };

    public static ExchangeDefinition? Find(string? code)
    {
        if (string.IsNullOrWhiteSpace(code)) return null;
        var normalized = code.Trim();
        return All.FirstOrDefault(e => string.Equals(e.Code, normalized, StringComparison.OrdinalIgnoreCase));
    }

    public static ExchangeDto ToDto(ExchangeDefinition exchange) => new()
    {
        Code = exchange.Code,
        Name = exchange.Name,
        Country = exchange.Country,
        Currency = exchange.Currency,
        SymbolCount = exchange.Symbols.Count,
        SupportsTrading = exchange.SupportsTrading
    };
}
