import { describe, expect, it } from 'vitest';
import { filterQuotes, formatChange, formatQuotePrice, formatVolume, sortQuotes } from './marketUtils';
import type { StockQuoteDto } from './types';

const quote = (symbol: string, name: string, price: number, changePercent: number, volume: number): StockQuoteDto => ({
  symbol, name, currency: 'TRY', price, changePercent, high: price, low: price, volume, retrievedAtUtc: ''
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
