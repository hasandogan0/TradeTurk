import axios from 'axios';
import { z } from 'zod';
import { API_BASE_URL } from './config';
import type { AuthResultDto, ExchangeDto, MarketTickerDto, OrderDto, OrderResultDto, PortfolioHistoryPointDto, PortfolioSummaryDto, StockHistoryDto, StockHistoryRange, StockQuoteDto, TradeMode, TradeResultDto, TransactionDto, UserDto, WalletDto } from './types';

/** Instant trades are rejected by the API when the executed price moves more than this from the quoted price. */
export const DEFAULT_MAX_SLIPPAGE_PERCENT = 2;

/** Header required by the API on cookie-authenticated endpoints (refresh/logout) as CSRF protection. */
const CSRF_HEADER = { 'X-TradeTurk-Csrf': '1' };

// The access token lives only in memory, so an XSS payload cannot read it from storage.
// The refresh token is an HttpOnly cookie set by the API and is never visible to JavaScript.
let accessToken: string | null = null;
const listeners = new Set<(token: string | null) => void>();

export const tokenStore = {
  get: () => accessToken,
  set: (token: string | null) => {
    accessToken = token;
    listeners.forEach((listener) => listener(token));
  },
  clear: () => tokenStore.set(null),
  subscribe: (listener: (token: string | null) => void) => {
    listeners.add(listener);
    return () => { listeners.delete(listener); };
  }
};

export const api = axios.create({
  baseURL: API_BASE_URL,
  withCredentials: true,
  headers: { 'Content-Type': 'application/json' }
});

api.interceptors.request.use((config) => {
  const token = tokenStore.get();
  if (token) config.headers.Authorization = `Bearer ${token}`;
  return config;
});

// Only one refresh request may be in flight: refresh tokens are rotated on every use,
// so parallel 401 responses must share the same refresh call.
let refreshInFlight: Promise<string> | null = null;

function refreshAccessToken(): Promise<string> {
  if (!refreshInFlight) {
    refreshInFlight = axios
      .post<AuthResultDto>(`${API_BASE_URL}/api/auth/refresh`, null, { withCredentials: true, headers: CSRF_HEADER })
      .then((refreshed) => {
        tokenStore.set(refreshed.data.token);
        return refreshed.data.token;
      })
      .finally(() => {
        refreshInFlight = null;
      });
  }

  return refreshInFlight;
}

api.interceptors.response.use(
  (response) => response,
  async (error) => {
    const original = error.config;
    const isAuthEndpoint = typeof original?.url === 'string' && original.url.startsWith('/api/auth/');
    if (error.response?.status === 401 && original && !original._retry && !isAuthEndpoint) {
      original._retry = true;
      try {
        const token = await refreshAccessToken();
        original.headers.Authorization = `Bearer ${token}`;
        return api(original);
      } catch {
        tokenStore.clear();
      }
    }

    if (!error.response) {
      return Promise.reject(new Error('API sunucusuna ulasilamiyor. Lutfen backend servisinin calistigindan emin olun.'));
    }

    const data = error.response?.data;
    const validationMessage = Array.isArray(data?.errors) && data.errors.length > 0 ? data.errors[0]?.errorMessage : undefined;
    const message = validationMessage ?? data?.message ?? data?.Message ?? error.message ?? 'Islem basarisiz oldu.';
    return Promise.reject(new Error(message));
  }
);

export const passwordSchema = z
  .string()
  .min(8)
  .max(128)
  .regex(/[A-Z]/)
  .regex(/[a-z]/)
  .regex(/[0-9]/);

export const PASSWORD_RULES_MESSAGE = 'Sifre 8-128 karakter olmali; en az bir buyuk harf, bir kucuk harf ve bir rakam icermelidir.';

export const registerSchema = z.object({
  fullName: z.string().min(2),
  email: z.string().email(),
  userName: z.string().min(3).max(80).regex(/^[A-Za-z0-9._-]+$/),
  password: passwordSchema
});

export const loginSchema = z.object({
  emailOrUserName: z.string().min(3),
  password: z.string().min(1)
});

export const tradeSchema = z.object({
  symbol: z.string().min(1),
  amount: z.number().positive(),
  requestedPrice: z.number().positive(),
  maxSlippagePercent: z.number().min(0).max(10).default(DEFAULT_MAX_SLIPPAGE_PERCENT)
});

export type RegisterRequest = z.infer<typeof registerSchema>;
export type LoginRequest = z.infer<typeof loginSchema>;
export type TradeRequest = z.input<typeof tradeSchema>;

function parseOrThrow<T>(schema: z.ZodType<T>, request: unknown, message: string): T {
  const result = schema.safeParse(request);
  if (!result.success) {
    throw new Error(message);
  }

  return result.data;
}

export async function register(request: RegisterRequest): Promise<AuthResultDto> {
  const body = parseOrThrow(registerSchema, request, `Lutfen ad soyad, gecerli email ve en az 3 karakterlik kullanici adi (harf, rakam, . _ -) girin. ${PASSWORD_RULES_MESSAGE}`);
  const response = await api.post<AuthResultDto>('/api/auth/register', body);
  tokenStore.set(response.data.token);
  return response.data;
}

export async function login(request: LoginRequest): Promise<AuthResultDto> {
  const body = parseOrThrow(loginSchema, request, 'Lutfen email/kullanici adi ve sifrenizi kontrol edin.');
  const response = await api.post<AuthResultDto>('/api/auth/login', body);
  tokenStore.set(response.data.token);
  return response.data;
}

export async function logout(): Promise<void> {
  try {
    if (tokenStore.get()) {
      await api.post('/api/auth/logout', null, { headers: CSRF_HEADER });
    }
  } finally {
    tokenStore.clear();
  }
}

/** Restores a session after a page reload using the HttpOnly refresh cookie. Returns null when there is none. */
export async function restoreSession(): Promise<string | null> {
  try {
    return await refreshAccessToken();
  } catch {
    tokenStore.clear();
    return null;
  }
}

export async function getMe(): Promise<UserDto> {
  const response = await api.get<UserDto>('/api/users/me');
  return response.data;
}

export async function updateMe(request: Omit<UserDto, 'id'>): Promise<UserDto> {
  const response = await api.put<UserDto>('/api/users/me', request);
  return response.data;
}

export async function changePassword(request: { currentPassword: string; newPassword: string }): Promise<{ message: string }> {
  if (!passwordSchema.safeParse(request.newPassword).success) {
    throw new Error(PASSWORD_RULES_MESSAGE);
  }

  const response = await api.put<{ message: string }>('/api/users/me/password', request);
  return response.data;
}

export async function getWallet(): Promise<WalletDto> {
  const response = await api.get<WalletDto>('/api/wallet/me');
  return response.data;
}

export async function getTransactions(): Promise<TransactionDto[]> {
  const response = await api.get<TransactionDto[]>('/api/transactions/me');
  return response.data;
}

export async function getPortfolioSummary(): Promise<PortfolioSummaryDto> {
  const response = await api.get<PortfolioSummaryDto>('/api/portfolio/summary/me');
  return response.data;
}

export async function getPortfolioHistory(range = '7D'): Promise<PortfolioHistoryPointDto[]> {
  const response = await api.get<PortfolioHistoryPointDto[]>('/api/portfolio/history/me', { params: { range } });
  return response.data;
}

export async function getMarketSymbols(): Promise<string[]> {
  const response = await api.get<string[]>('/api/markets/symbols');
  return response.data;
}

export async function getMarketTickers(): Promise<MarketTickerDto[]> {
  const response = await api.get<MarketTickerDto[]>('/api/markets/tickers');
  return response.data;
}

export async function executeTrade(mode: TradeMode, request: TradeRequest): Promise<TradeResultDto> {
  const endpoint = mode === 'buy' ? '/api/trade/buy' : '/api/trade/sell';
  const body = parseOrThrow(tradeSchema, request, 'Lutfen gecerli sembol, miktar ve fiyat girin.');
  const response = await api.post<TradeResultDto>(endpoint, body);
  return response.data;
}

export async function createOrder(request: { symbol: string; side: 'BUY' | 'SELL'; type: string; quantity: number; price?: number; triggerPrice?: number }): Promise<OrderResultDto> {
  const response = await api.post<OrderResultDto>('/api/orders', request);
  return response.data;
}

export async function getOpenOrders(): Promise<OrderDto[]> {
  const response = await api.get<OrderDto[]>('/api/orders/open');
  return response.data;
}

export async function getOrderHistory(): Promise<OrderDto[]> {
  const response = await api.get<OrderDto[]>('/api/orders/history');
  return response.data;
}

export async function cancelOrder(id: string): Promise<OrderResultDto> {
  const response = await api.delete<OrderResultDto>(`/api/orders/${id}`);
  return response.data;
}

export async function getExchanges(): Promise<ExchangeDto[]> {
  const response = await api.get<ExchangeDto[]>('/api/markets/exchanges');
  return response.data;
}

export async function getExchangeQuotes(code: string): Promise<StockQuoteDto[]> {
  const response = await api.get<StockQuoteDto[]>(`/api/markets/exchanges/${encodeURIComponent(code)}/quotes`);
  return response.data;
}

export async function getStockHistory(code: string, symbol: string, range: StockHistoryRange): Promise<StockHistoryDto> {
  const response = await api.get<StockHistoryDto>(`/api/markets/exchanges/${encodeURIComponent(code)}/symbols/${encodeURIComponent(symbol)}/history`, { params: { range } });
  return response.data;
}
