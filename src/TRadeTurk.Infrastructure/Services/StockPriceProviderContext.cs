using TRadeTurk.Application.Common;
using TRadeTurk.Application.Common.Interfaces;

namespace TRadeTurk.Infrastructure.Services;

/// <summary>
/// Routes stock symbols to the stock data provider and converts their price to USDT (the wallet currency).
/// Every other symbol goes to the regular crypto price provider.
/// </summary>
public class StockPriceProviderContext : IPriceProviderContext
{
    private readonly IPriceProviderContext _cryptoProvider;
    private readonly IStockMarketDataService _stocks;
    private readonly IFxRateService _fxRates;

    public StockPriceProviderContext(IPriceProviderContext cryptoProvider, IStockMarketDataService stocks, IFxRateService fxRates)
    {
        _cryptoProvider = cryptoProvider;
        _stocks = stocks;
        _fxRates = fxRates;
    }

    public async Task<decimal> GetCurrentPriceAsync(string symbol, CancellationToken cancellationToken = default)
    {
        if (!TradableSymbols.TryGetStock(symbol, out var exchange, out var baseSymbol))
        {
            return await _cryptoProvider.GetCurrentPriceAsync(symbol, cancellationToken);
        }

        return await GetStockPriceAsync(exchange, baseSymbol, cancellationToken);
    }

    public async Task<decimal> GetLivePriceAsync(string symbol, CancellationToken cancellationToken = default)
    {
        if (!TradableSymbols.TryGetStock(symbol, out var exchange, out var baseSymbol))
        {
            return await _cryptoProvider.GetLivePriceAsync(symbol, cancellationToken);
        }

        // Stock quotes have no demo fallback: a failed request already yields 0.
        return await GetStockPriceAsync(exchange, baseSymbol, cancellationToken);
    }

    public async Task<decimal> GetMarketTradePriceAsync(string symbol, CancellationToken cancellationToken = default)
    {
        return TradableSymbols.TryGetStock(symbol, out var exchange, out var baseSymbol)
            ? await GetStockPriceAsync(exchange, baseSymbol, cancellationToken)
            : await _cryptoProvider.GetMarketTradePriceAsync(symbol, cancellationToken);
    }

    private async Task<decimal> GetStockPriceAsync(ExchangeDefinition exchange, string baseSymbol, CancellationToken cancellationToken)
    {
        var quote = await _stocks.GetQuoteAsync(exchange, baseSymbol, cancellationToken);
        if (quote is null || quote.Price <= 0) return 0m;

        var rate = await _fxRates.GetUsdtPerUnitAsync(exchange.Currency, cancellationToken);
        return rate > 0 ? quote.Price * rate : 0m;
    }
}
