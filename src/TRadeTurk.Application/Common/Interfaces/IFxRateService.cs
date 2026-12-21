namespace TRadeTurk.Application.Common.Interfaces;

public interface IFxRateService
{
    /// <summary>How many USDT one unit of <paramref name="currency"/> is worth (USD and USDT are treated as 1:1). Returns 0 when the rate is unavailable.</summary>
    Task<decimal> GetUsdtPerUnitAsync(string currency, CancellationToken cancellationToken = default);
}
