using MediatR;
using TRadeTurk.Application.Common;
using TRadeTurk.Application.Common.Interfaces;
using TRadeTurk.Application.DTOs;
using TRadeTurk.Domain.Exceptions;

namespace TRadeTurk.Application.Features.Markets.Queries;

public class GetExchangeQuotesQuery : IRequest<IReadOnlyCollection<StockQuoteDto>>
{
    public GetExchangeQuotesQuery(string exchangeCode)
    {
        ExchangeCode = exchangeCode;
    }

    public string ExchangeCode { get; }
}

public class GetExchangeQuotesQueryHandler : IRequestHandler<GetExchangeQuotesQuery, IReadOnlyCollection<StockQuoteDto>>
{
    private readonly IStockMarketDataService _stockMarketDataService;
    private readonly IMarketDataService _marketDataService;
    private readonly IFxRateService _fxRateService;

    public GetExchangeQuotesQueryHandler(
        IStockMarketDataService stockMarketDataService,
        IMarketDataService marketDataService,
        IFxRateService fxRateService)
    {
        _stockMarketDataService = stockMarketDataService;
        _marketDataService = marketDataService;
        _fxRateService = fxRateService;
    }

    public async Task<IReadOnlyCollection<StockQuoteDto>> Handle(GetExchangeQuotesQuery request, CancellationToken cancellationToken)
    {
        var exchange = ExchangeCatalog.Find(request.ExchangeCode)
            ?? throw new DomainException("Desteklenmeyen borsa.");

        if (exchange.Code == ExchangeCatalog.Crypto)
        {
            var tickers = await _marketDataService.GetTickersAsync(exchange.Symbols, cancellationToken);
            return tickers.Select(t => new StockQuoteDto
            {
                Symbol = t.Symbol,
                TradingSymbol = t.Symbol,
                Name = t.Symbol.EndsWith("USDT", StringComparison.Ordinal) ? t.Symbol[..^4] : t.Symbol,
                Currency = exchange.Currency,
                Price = t.Price,
                PriceUsdt = t.Price,
                ChangePercent = t.ChangePercent24h,
                High = t.High24h,
                Low = t.Low24h,
                Volume = t.Volume24h,
                RetrievedAtUtc = t.RetrievedAtUtc
            }).ToArray();
        }

        var quotes = await _stockMarketDataService.GetQuotesAsync(exchange, cancellationToken);
        var rate = quotes.Count == 0 ? 0m : await _fxRateService.GetUsdtPerUnitAsync(exchange.Currency, cancellationToken);

        foreach (var quote in quotes)
        {
            quote.TradingSymbol = exchange.ToTradingSymbol(quote.Symbol);
            quote.PriceUsdt = rate > 0 ? quote.Price * rate : 0m;
        }

        return quotes;
    }
}
