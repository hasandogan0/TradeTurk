namespace TRadeTurk.Application.Common;

/// <summary>Resolves symbols that can be bought and sold: crypto pairs and stocks listed in <see cref="ExchangeCatalog"/>.</summary>
public static class TradableSymbols
{
    public static bool TryGetStock(string? symbol, out ExchangeDefinition exchange, out string baseSymbol)
    {
        exchange = null!;
        baseSymbol = string.Empty;
        if (string.IsNullOrWhiteSpace(symbol)) return false;

        var normalized = symbol.Trim().ToUpperInvariant();
        foreach (var candidate in ExchangeCatalog.All.Where(e => e.Code != ExchangeCatalog.Crypto))
        {
            foreach (var stockSymbol in candidate.Symbols)
            {
                if (candidate.ToTradingSymbol(stockSymbol) == normalized)
                {
                    exchange = candidate;
                    baseSymbol = stockSymbol;
                    return true;
                }
            }
        }

        return false;
    }

    public static bool IsStock(string? symbol) => TryGetStock(symbol, out _, out _);

    public static bool IsTradable(string? symbol)
    {
        return !string.IsNullOrWhiteSpace(symbol) && (MarketSymbols.IsSupported(symbol) || IsStock(symbol));
    }
}
