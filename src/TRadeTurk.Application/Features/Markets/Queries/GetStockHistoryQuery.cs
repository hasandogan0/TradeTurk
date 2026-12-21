using MediatR;
using TRadeTurk.Application.Common;
using TRadeTurk.Application.Common.Interfaces;
using TRadeTurk.Application.DTOs;
using TRadeTurk.Domain.Exceptions;

namespace TRadeTurk.Application.Features.Markets.Queries;

public class GetStockHistoryQuery : IRequest<StockHistoryDto>
{
    public GetStockHistoryQuery(string exchangeCode, string symbol, string range)
    {
        ExchangeCode = exchangeCode;
        Symbol = symbol;
        Range = range;
    }

    public string ExchangeCode { get; }
    public string Symbol { get; }
    public string Range { get; }
}

public class GetStockHistoryQueryHandler : IRequestHandler<GetStockHistoryQuery, StockHistoryDto>
{
    private readonly IStockMarketDataService _stockMarketDataService;

    public GetStockHistoryQueryHandler(IStockMarketDataService stockMarketDataService)
    {
        _stockMarketDataService = stockMarketDataService;
    }

    public async Task<StockHistoryDto> Handle(GetStockHistoryQuery request, CancellationToken cancellationToken)
    {
        var exchange = ExchangeCatalog.Find(request.ExchangeCode);
        if (exchange is null || exchange.Code == ExchangeCatalog.Crypto)
        {
            throw new DomainException("Desteklenmeyen borsa.");
        }

        // Only catalog symbols reach the provider, so callers cannot use this endpoint as an open proxy.
        var symbol = exchange.Symbols.FirstOrDefault(s => string.Equals(s, request.Symbol.Trim(), StringComparison.OrdinalIgnoreCase))
            ?? throw new DomainException("Desteklenmeyen hisse.");
        var range = StockHistoryRange.Find(request.Range)
            ?? throw new DomainException("Desteklenmeyen zaman aralığı.");

        return await _stockMarketDataService.GetHistoryAsync(exchange, symbol, range, cancellationToken)
            ?? new StockHistoryDto { Symbol = symbol, Currency = exchange.Currency, Range = range.Code };
    }
}
