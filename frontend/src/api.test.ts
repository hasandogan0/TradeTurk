import axios from 'axios';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { passwordSchema, restoreSession, tokenStore, tradeSchema, DEFAULT_MAX_SLIPPAGE_PERCENT } from './api';

afterEach(() => {
  vi.restoreAllMocks();
  tokenStore.clear();
});

describe('passwordSchema', () => {
  it.each(['Short1A', 'alllowercase1', 'ALLUPPERCASE1', 'NoDigitsHere'])('rejects weak password %s', (password) => {
    expect(passwordSchema.safeParse(password).success).toBe(false);
  });

  it('accepts a strong password', () => {
    expect(passwordSchema.safeParse('Strong12345').success).toBe(true);
  });
});

describe('tradeSchema', () => {
  it('applies the default slippage tolerance', () => {
    const parsed = tradeSchema.parse({ symbol: 'BTCUSDT', amount: 1, requestedPrice: 100 });
    expect(parsed.maxSlippagePercent).toBe(DEFAULT_MAX_SLIPPAGE_PERCENT);
  });
});

describe('tokenStore', () => {
  it('keeps the access token in memory and notifies subscribers', () => {
    const listener = vi.fn();
    const unsubscribe = tokenStore.subscribe(listener);

    tokenStore.set('abc');
    unsubscribe();
    tokenStore.set('def');

    expect(listener).toHaveBeenCalledTimes(1);
    expect(listener).toHaveBeenCalledWith('abc');
    expect(globalThis.sessionStorage?.getItem?.('tradeturk_token') ?? null).toBeNull();
  });
});

describe('restoreSession', () => {
  it('shares a single refresh request between concurrent callers', async () => {
    let resolve!: (value: unknown) => void;
    const post = vi.spyOn(axios, 'post').mockReturnValue(new Promise((r) => { resolve = r; }) as never);

    const first = restoreSession();
    const second = restoreSession();
    resolve({ data: { token: 'new-token', user: {} } });

    await expect(Promise.all([first, second])).resolves.toEqual(['new-token', 'new-token']);
    expect(post).toHaveBeenCalledTimes(1);
    expect(post.mock.calls[0][2]).toMatchObject({ withCredentials: true, headers: { 'X-TradeTurk-Csrf': '1' } });
    expect(tokenStore.get()).toBe('new-token');
  });

  it('returns null and clears the token when there is no session', async () => {
    vi.spyOn(axios, 'post').mockRejectedValue(new Error('401'));
    tokenStore.set('stale');

    await expect(restoreSession()).resolves.toBeNull();
    expect(tokenStore.get()).toBeNull();
  });
});
