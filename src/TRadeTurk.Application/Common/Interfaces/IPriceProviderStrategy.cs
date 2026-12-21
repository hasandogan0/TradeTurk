namespace TRadeTurk.Application.Common.Interfaces;

public interface IPriceProviderStrategy
{
    string ProviderName { get; }
    /// <summary>Price to display. May be an old or demo price when the provider is unreachable.</summary>
    Task<decimal> GetCurrentPriceAsync(string symbol, CancellationToken cancellationToken = default);

    /// <summary>Price that orders may execute at. Returns 0 when no live price is available; never an old or demo price.</summary>
    Task<decimal> GetLivePriceAsync(string symbol, CancellationToken cancellationToken = default);
}
