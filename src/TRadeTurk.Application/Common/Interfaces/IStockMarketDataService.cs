using TRadeTurk.Application.Common;
using TRadeTurk.Application.DTOs;

namespace TRadeTurk.Application.Common.Interfaces;

public interface IStockMarketDataService
{
    /// <summary>Returns live quotes for the exchange's symbols. Symbols that cannot be fetched are skipped.</summary>
    Task<IReadOnlyCollection<StockQuoteDto>> GetQuotesAsync(ExchangeDefinition exchange, CancellationToken cancellationToken = default);

    /// <summary>Returns a single quote, or null when the symbol cannot be fetched.</summary>
    Task<StockQuoteDto?> GetQuoteAsync(ExchangeDefinition exchange, string symbol, CancellationToken cancellationToken = default);

    /// <summary>Returns the price history for a chart range, or null when it cannot be fetched.</summary>
    Task<StockHistoryDto?> GetHistoryAsync(ExchangeDefinition exchange, string symbol, StockHistoryRange range, CancellationToken cancellationToken = default);
}
