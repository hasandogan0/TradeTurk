namespace TRadeTurk.Application.Common.Interfaces;

public interface IPriceProviderContext
{
    /// <summary>Price to display. May be an old or demo price when the provider is unreachable.</summary>
    Task<decimal> GetCurrentPriceAsync(string symbol, CancellationToken cancellationToken = default);

    /// <summary>Price that orders may execute at. Returns 0 when no live price is available; never an old or demo price.</summary>
    Task<decimal> GetLivePriceAsync(string symbol, CancellationToken cancellationToken = default);

    /// <summary>
    /// Price for trades the user executes right away (buy, sell, market order). Same as the live price unless
    /// PriceProvider:AllowDemoTrades is on (development only), which also accepts old and demo prices.
    /// </summary>
    Task<decimal> GetMarketTradePriceAsync(string symbol, CancellationToken cancellationToken = default);
}
