import { useQueries, useQuery } from '@tanstack/react-query';
import { getExchangeQuotes, getExchanges } from './api';
import { displaySymbol, filterQuotes, formatChange, formatQuotePrice } from './marketUtils';
import type { StockQuoteDto } from './types';

export type StockTarget = { exchange: string; symbol: string };

const MAX_PER_EXCHANGE = 6;

/** Searches every stock exchange (crypto is searched separately from the live price feed). */
export function useStockSearch(query: string) {
  const enabled = query.trim().length > 0;
  const exchangesQuery = useQuery({ queryKey: ['exchanges'], queryFn: getExchanges, staleTime: 5 * 60_000, enabled });
  const exchanges = (exchangesQuery.data ?? []).filter((item) => item.code !== 'CRYPTO');
  const quoteQueries = useQueries({
    queries: exchanges.map((item) => ({
      queryKey: ['exchange-quotes', item.code],
      queryFn: () => getExchangeQuotes(item.code),
      staleTime: 30_000,
      enabled
    }))
  });

  return {
    groups: exchanges
      .map((item, index) => ({ exchange: item, quotes: filterQuotes(quoteQueries[index].data ?? [], query).slice(0, MAX_PER_EXCHANGE) }))
      .filter((group) => group.quotes.length > 0),
    isLoading: exchangesQuery.isLoading || quoteQueries.some((item) => item.isLoading),
    isError: exchangesQuery.isError || quoteQueries.some((item) => item.isError)
  };
}

export function StockSearchResults({ groups, onSelect }: { groups: ReturnType<typeof useStockSearch>['groups']; onSelect: (target: StockTarget) => void }) {
  return (
    <>
      {groups.map(({ exchange, quotes }) => (
        <div key={exchange.code} className="space-y-1 p-2">
          <div className="px-3 py-2 text-xs font-bold uppercase tracking-wider text-slate-500">{exchange.name}</div>
          {quotes.map((quote) => <StockRow key={quote.symbol} quote={quote} onClick={() => onSelect({ exchange: exchange.code, symbol: quote.symbol })} />)}
        </div>
      ))}
    </>
  );
}

function StockRow({ quote, onClick }: { quote: StockQuoteDto; onClick: () => void }) {
  return (
    <button onClick={onClick} className="flex w-full items-center justify-between gap-3 rounded-xl p-3 text-left transition hover:bg-white/5">
      <div className="min-w-0">
        <div className="font-black text-white">{displaySymbol(quote.symbol)}</div>
        <div className="truncate text-sm font-medium text-slate-500">{quote.name}</div>
      </div>
      <div className="shrink-0 text-right">
        <div className="font-bold text-white">{formatQuotePrice(quote.price, quote.currency)}</div>
        <div className={`text-sm font-bold ${quote.changePercent >= 0 ? 'text-accent' : 'text-danger'}`}>{formatChange(quote.changePercent)}</div>
      </div>
    </button>
  );
}
