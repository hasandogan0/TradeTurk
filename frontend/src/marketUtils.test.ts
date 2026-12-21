import { describe, expect, it } from 'vitest';
import { displaySymbol, estimateTrade, filterQuotes, formatChange, formatQuotePrice, formatVolume, isValidQuantity, rangeChange, sortQuotes } from './marketUtils';
import type { StockQuoteDto } from './types';

const quote = (symbol: string, name: string, price: number, changePercent: number, volume: number): StockQuoteDto => ({
  symbol, tradingSymbol: symbol, name, currency: 'TRY', price, priceUsdt: price, changePercent, high: price, low: price, volume, retrievedAtUtc: ''
});

const sample = [
  quote('THYAO', 'Türk Hava Yolları', 340, 0.5, 19_000_000),
  quote('GARAN', 'Garanti BBVA', 120, -1.2, 40_000_000),
  quote('ASELS', 'Aselsan', 200, 3.1, 5_000_000)
];

describe('filterQuotes', () => {
  it('returns everything for an empty query', () => {
    expect(filterQuotes(sample, '  ')).toHaveLength(3);
  });

  it('matches symbol or company name case-insensitively', () => {
    expect(filterQuotes(sample, 'thy').map((q) => q.symbol)).toEqual(['THYAO']);
    expect(filterQuotes(sample, 'GARANTİ').map((q) => q.symbol)).toEqual(['GARAN']);
  });

  it('ignores accents and the Turkish dotted/dotless i', () => {
    const quotes = [quote('ISCTR', 'Türkiye İş Bankası', 10, 0, 1), quote('BIMAS', 'BİM Mağazalar', 10, 0, 1)];
    for (const term of ['isctr', 'ISCTR', 'ısctr', 'is bankasi', 'İŞ BANKASI']) {
      expect(filterQuotes(quotes, term).map((q) => q.symbol)).toEqual(['ISCTR']);
    }
    expect(filterQuotes(quotes, 'bimas').map((q) => q.symbol)).toEqual(['BIMAS']);
  });

  it('returns nothing when no quote matches', () => {
    expect(filterQuotes(sample, 'zzz')).toEqual([]);
  });
});

describe('sortQuotes', () => {
  it('sorts by symbol, change, price and volume without mutating the input', () => {
    const original = [...sample];
    expect(sortQuotes(sample, 'symbol').map((q) => q.symbol)).toEqual(['ASELS', 'GARAN', 'THYAO']);
    expect(sortQuotes(sample, 'change').map((q) => q.symbol)).toEqual(['ASELS', 'THYAO', 'GARAN']);
    expect(sortQuotes(sample, 'price').map((q) => q.symbol)).toEqual(['THYAO', 'ASELS', 'GARAN']);
    expect(sortQuotes(sample, 'volume').map((q) => q.symbol)).toEqual(['GARAN', 'THYAO', 'ASELS']);
    expect(sample).toEqual(original);
  });
});

describe('formatters', () => {
  it('adds a sign to positive changes only', () => {
    expect(formatChange(1.234)).toBe('+1.23%');
    expect(formatChange(-0.5)).toBe('-0.50%');
    expect(formatChange(0)).toBe('0.00%');
  });

  it('abbreviates large volumes', () => {
    expect(formatVolume(2_500_000_000)).toBe('2.50 Mr');
    expect(formatVolume(19_363_980)).toBe('19.36 Mn');
    expect(formatVolume(1_500)).toBe('1.5 B');
    expect(formatVolume(12)).toBe('12');
  });

  it('formats prices in the quote currency and maps USDT to USD', () => {
    expect(formatQuotePrice(339.5, 'TRY')).toContain('339,50');
    expect(formatQuotePrice(10, 'USDT')).toContain('10');
    expect(formatQuotePrice(5, 'NOT_A_CURRENCY')).toBe('5.00 NOT_A_CURRENCY');
  });
});

describe('estimateTrade', () => {
  it('adds the 0.1% commission to buys and subtracts it from sells', () => {
    const buy = estimateTrade('buy', 10, 100);
    const sell = estimateTrade('sell', 10, 100);
    expect(buy).toEqual({ gross: 1000, fee: 1, total: 1001 });
    expect(sell).toEqual({ gross: 1000, fee: 1, total: 999 });
  });

  it('is zero for a zero quantity', () => {
    expect(estimateTrade('buy', 0, 50).total).toBe(0);
  });
});

describe('isValidQuantity', () => {
  it('rejects non-positive and non-finite values', () => {
    for (const value of [0, -1, NaN, Infinity]) {
      expect(isValidQuantity(value, false)).toBe(false);
    }
  });

  it('requires whole numbers for stocks but allows fractions otherwise', () => {
    expect(isValidQuantity(2.5, true)).toBe(false);
    expect(isValidQuantity(3, true)).toBe(true);
    expect(isValidQuantity(0.25, false)).toBe(true);
  });
});

describe('rangeChange', () => {
  const points = [{ timeUtc: '', close: 100 }, { timeUtc: '', close: 110 }];

  it('uses the previous close for a day and the first point for longer ranges', () => {
    expect(rangeChange({ symbol: 'A', currency: 'TRY', range: '1D', previousClose: 88, points })).toBeCloseTo(25);
    expect(rangeChange({ symbol: 'A', currency: 'TRY', range: '1M', previousClose: 88, points })).toBeCloseTo(10);
  });

  it('is null without points', () => {
    expect(rangeChange({ symbol: 'A', currency: 'TRY', range: '1D', points: [] })).toBeNull();
  });
});

describe('displaySymbol', () => {
  it('strips the BIST suffix and the USDT quote asset', () => {
    expect(displaySymbol('THYAO.IS')).toBe('THYAO');
    expect(displaySymbol('BTCUSDT')).toBe('BTC');
    expect(displaySymbol('AAPL')).toBe('AAPL');
  });
});
