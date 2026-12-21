using Microsoft.Extensions.Configuration;
using TRadeTurk.Application.Common.Interfaces;

namespace TRadeTurk.Infrastructure.Services;

public class PriceProviderContext : IPriceProviderContext
{
    private readonly IEnumerable<IPriceProviderStrategy> _strategies;
    private readonly IConfiguration _configuration;

    public PriceProviderContext(IEnumerable<IPriceProviderStrategy> strategies, IConfiguration configuration)
    {
        _strategies = strategies;
        _configuration = configuration;
    }

    public Task<decimal> GetCurrentPriceAsync(string symbol, CancellationToken cancellationToken = default)
    {
        return GetActiveStrategy().GetCurrentPriceAsync(symbol, cancellationToken);
    }

    public Task<decimal> GetLivePriceAsync(string symbol, CancellationToken cancellationToken = default)
    {
        return GetActiveStrategy().GetLivePriceAsync(symbol, cancellationToken);
    }

    public Task<decimal> GetMarketTradePriceAsync(string symbol, CancellationToken cancellationToken = default)
    {
        // Off unless explicitly enabled, so a missing setting is safe in production.
        var allowDemoTrades = bool.TryParse(_configuration["PriceProvider:AllowDemoTrades"], out var allowed) && allowed;
        return allowDemoTrades
            ? GetCurrentPriceAsync(symbol, cancellationToken)
            : GetLivePriceAsync(symbol, cancellationToken);
    }

    private IPriceProviderStrategy GetActiveStrategy()
    {
        var activeProvider = _configuration["PriceProvider:Active"] ?? "Binance";
        return _strategies.FirstOrDefault(s => string.Equals(s.ProviderName, activeProvider, StringComparison.OrdinalIgnoreCase))
            ?? _strategies.First(s => s.ProviderName == "Binance");
    }
}
