import type { StockQuoteDto } from './types';

export type QuoteSort = 'symbol' | 'price' | 'change' | 'volume';

export function filterQuotes(quotes: StockQuoteDto[], query: string): StockQuoteDto[] {
  const term = query.trim().toLocaleLowerCase('tr-TR');
  if (!term) return quotes;
  return quotes.filter(
    (quote) =>
      quote.symbol.toLocaleLowerCase('tr-TR').includes(term) ||
      quote.name.toLocaleLowerCase('tr-TR').includes(term)
  );
}

export function sortQuotes(quotes: StockQuoteDto[], sort: QuoteSort): StockQuoteDto[] {
  const copy = [...quotes];
  switch (sort) {
    case 'price':
      return copy.sort((a, b) => b.price - a.price);
    case 'change':
      return copy.sort((a, b) => b.changePercent - a.changePercent);
    case 'volume':
      return copy.sort((a, b) => b.volume - a.volume);
    default:
      return copy.sort((a, b) => a.symbol.localeCompare(b.symbol));
  }
}

export function formatQuotePrice(value: number, currency: string): string {
  const code = currency === 'USDT' ? 'USD' : currency;
  try {
    return new Intl.NumberFormat('tr-TR', {
      style: 'currency',
      currency: code,
      maximumFractionDigits: value >= 100 ? 2 : 4
    }).format(value);
  } catch {
    return `${value.toFixed(2)} ${currency}`;
  }
}

export function formatChange(value: number): string {
  const sign = value > 0 ? '+' : '';
  return `${sign}${value.toFixed(2)}%`;
}

export function formatVolume(value: number): string {
  if (value >= 1_000_000_000) return `${(value / 1_000_000_000).toFixed(2)} Mr`;
  if (value >= 1_000_000) return `${(value / 1_000_000).toFixed(2)} Mn`;
  if (value >= 1_000) return `${(value / 1_000).toFixed(1)} B`;
  return String(Math.round(value));
}

export const COMMISSION_RATE = 0.001;

export type TradeEstimate = { gross: number; fee: number; total: number };

/** Estimated USDT cost (buy) or proceeds (sell) of a market trade, including the 0.1% commission. */
export function estimateTrade(mode: 'buy' | 'sell', quantity: number, priceUsdt: number): TradeEstimate {
  const gross = quantity * priceUsdt;
  const fee = gross * COMMISSION_RATE;
  return { gross, fee, total: mode === 'buy' ? gross + fee : gross - fee };
}

/** Stocks can only be traded in whole shares; crypto allows fractions. */
export function isValidQuantity(value: number, wholeUnitsOnly: boolean): boolean {
  if (!Number.isFinite(value) || value <= 0) return false;
  return !wholeUnitsOnly || Number.isInteger(value);
}

export function displaySymbol(symbol: string): string {
  return symbol.replace(/\.IS$/, '').replace(/USDT$/, '');
}
