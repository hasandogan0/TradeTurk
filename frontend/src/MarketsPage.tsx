import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { AlertCircle, Globe2, Loader2, Search, X } from 'lucide-react';
import { useEffect, useState } from 'react';
import { executeTrade, getExchangeQuotes, getExchanges } from './api';
import { StockDetail } from './StockDetail';
import type { StockTarget } from './StockSearchResults';
import type { AssetDto, StockQuoteDto, TradeMode } from './types';
import { displaySymbol, estimateTrade, filterQuotes, formatChange, formatQuotePrice, formatVolume, isValidQuantity, sortQuotes, type QuoteSort } from './marketUtils';

type Notice = { type: 'success' | 'error'; message: string };

const sortOptions: [QuoteSort, string][] = [
  ['symbol', 'Sembol'],
  ['change', 'Değişim'],
  ['price', 'Fiyat'],
  ['volume', 'Hacim']
];

type Props = {
  assets: AssetDto[];
  setNotice: (notice: Notice) => void;
  /** The company whose detail is open, or null for the list. */
  detail: StockTarget | null;
  setDetail: (target: StockTarget | null) => void;
};

export function MarketsPage({ assets, setNotice, detail, setDetail }: Props) {
  const [tradeTarget, setTradeTarget] = useState<StockQuoteDto | null>(null);
  const [exchangeCode, setExchangeCode] = useState(detail?.exchange ?? 'BIST');
  const [search, setSearch] = useState('');
  const [sort, setSort] = useState<QuoteSort>('volume');

  // Opening a company from the global search also switches to its exchange.
  useEffect(() => {
    if (detail) setExchangeCode(detail.exchange);
  }, [detail]);

  const exchangesQuery = useQuery({ queryKey: ['exchanges'], queryFn: getExchanges, staleTime: 5 * 60_000 });
  const quotesQuery = useQuery({
    queryKey: ['exchange-quotes', exchangeCode],
    queryFn: () => getExchangeQuotes(exchangeCode),
    refetchInterval: 30_000
  });

  const exchange = exchangesQuery.data?.find((item) => item.code === exchangeCode);
  const quotes = sortQuotes(filterQuotes(quotesQuery.data ?? [], search), sort);

  const assetFor = (quote: StockQuoteDto) => assets.find((asset) => asset.symbol === quote.tradingSymbol);
  const detailQuote = detail && detail.exchange === exchangeCode ? quotesQuery.data?.find((item) => item.symbol === detail.symbol) : undefined;
  const tradeDialog = tradeTarget && (
    <TradeDialog quote={tradeTarget} held={assetFor(tradeTarget)?.amount ?? 0} onClose={() => setTradeTarget(null)} setNotice={setNotice} />
  );

  if (detail && detailQuote) {
    return (
      <>
        <StockDetail
          key={`${detail.exchange}-${detail.symbol}`}
          exchangeCode={exchangeCode}
          exchangeName={exchange?.name ?? exchangeCode}
          quote={detailQuote}
          asset={assetFor(detailQuote)}
          canTrade={exchange?.supportsTrading ?? false}
          onBack={() => setDetail(null)}
          onTrade={() => setTradeTarget(detailQuote)}
        />
        {tradeDialog}
      </>
    );
  }

  return (
    <div className="space-y-6">
      <div>
        <h1 className="flex items-center gap-3 text-2xl font-black text-white"><Globe2 className="text-accent" /> Borsalar</h1>
        <p className="mt-1 text-sm text-slate-400">Borsa seçin, şirketleri canlı fiyatlarıyla görün. Grafiği ve ayrıntıları için şirkete tıklayın. Veriler 30 saniyede bir yenilenir; hisse verileri gecikmeli olabilir.</p>
      </div>

      <div className="flex flex-wrap gap-3" role="tablist" aria-label="Borsalar">
        {(exchangesQuery.data ?? []).map((item) => (
          <button
            key={item.code}
            role="tab"
            aria-selected={item.code === exchangeCode}
            onClick={() => { setDetail(null); setExchangeCode(item.code); setSearch(''); }}
            className={`rounded-2xl border px-5 py-3 text-left transition ${item.code === exchangeCode ? 'border-accent bg-accent/15 text-accent' : 'border-line bg-panel text-slate-300 hover:bg-white/[0.06]'}`}
          >
            <div className="text-base font-black">{item.name}</div>
            <div className="text-xs font-medium text-slate-400">{item.country} · {item.currency} · {item.symbolCount} sembol</div>
          </button>
        ))}
      </div>

      <section className="overflow-hidden rounded-2xl border border-line bg-panel/95 shadow-2xl">
        <div className="flex flex-wrap items-center gap-3 border-b border-line bg-white/[0.02] p-4">
          <label className="flex min-h-[44px] flex-1 items-center gap-2 rounded-xl border border-line bg-panelSoft px-3">
            <Search size={18} className="text-slate-400" />
            <input
              value={search}
              onChange={(event) => setSearch(event.target.value)}
              placeholder="Sembol veya şirket ara"
              aria-label="Sembol veya şirket ara"
              className="w-full bg-transparent text-base text-white outline-none"
            />
          </label>
          <div className="flex gap-2">
            {sortOptions.map(([value, label]) => (
              <button key={value} onClick={() => setSort(value)} className={`min-h-[44px] rounded-xl px-3 text-sm font-bold ${sort === value ? 'bg-accent/15 text-accent' : 'text-slate-400 hover:bg-white/[0.06]'}`}>{label}</button>
            ))}
          </div>
          {quotesQuery.isFetching && <Loader2 className="animate-spin text-slate-400" size={20} />}
        </div>

        {quotesQuery.isLoading && <div className="p-8 text-center text-slate-400">Veriler yükleniyor…</div>}
        {quotesQuery.isError && (
          <div className="p-8 text-center text-warn-200"><AlertCircle className="mx-auto mb-2" /> Veriler alınamadı. Biraz sonra tekrar deneyin.</div>
        )}
        {quotesQuery.isSuccess && quotes.length === 0 && (
          <div className="p-8 text-center text-slate-400">{search ? 'Aramanızla eşleşen sonuç yok.' : 'Bu borsa için şu anda veri alınamadı.'}</div>
        )}
        {quotes.length > 0 && (
          <div className="overflow-x-auto">
            <table className="w-full min-w-[640px] text-left">
              <thead className="text-xs uppercase tracking-wider text-slate-400">
                <tr>
                  <th className="px-4 py-3">Sembol</th>
                  <th className="px-4 py-3">Şirket</th>
                  <th className="px-4 py-3 text-right">Fiyat</th>
                  <th className="px-4 py-3 text-right">Değişim</th>
                  <th className="px-4 py-3 text-right">Gün Aralığı</th>
                  <th className="px-4 py-3 text-right">Hacim</th>
                  <th className="px-4 py-3 text-right">İşlem</th>
                </tr>
              </thead>
              <tbody>
                {quotes.map((quote) => (
                  <tr key={quote.symbol} onClick={() => setDetail({ exchange: exchangeCode, symbol: quote.symbol })} className="cursor-pointer border-t border-line/60 hover:bg-white/[0.03]">
                    <td className="px-4 py-3 font-black text-white"><button aria-label={`${displaySymbol(quote.symbol)} ayrıntıları`} className="underline-offset-4 hover:underline">{quote.symbol}</button></td>
                    <td className="px-4 py-3 text-slate-300">{quote.name}</td>
                    <td className="px-4 py-3 text-right font-bold text-white">{formatQuotePrice(quote.price, quote.currency)}</td>
                    <td className={`px-4 py-3 text-right font-bold ${quote.changePercent >= 0 ? 'text-accent' : 'text-danger'}`}>{formatChange(quote.changePercent)}</td>
                    <td className="px-4 py-3 text-right text-sm text-slate-400">{formatQuotePrice(quote.low, quote.currency)} – {formatQuotePrice(quote.high, quote.currency)}</td>
                    <td className="px-4 py-3 text-right text-slate-300">{formatVolume(quote.volume)}</td>
                    <td className="px-4 py-3 text-right">
                      {exchange?.supportsTrading && (
                        <button
                          disabled={quote.priceUsdt <= 0}
                          onClick={(event) => { event.stopPropagation(); setTradeTarget(quote); }}
                          className="min-h-[36px] whitespace-nowrap rounded-lg bg-accent/15 px-3 text-sm font-black text-accent hover:bg-accent/25 disabled:cursor-not-allowed disabled:opacity-40"
                        >Al / Sat</button>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
        {exchange && !exchange.supportsTrading && (
          <p className="border-t border-line p-3 text-xs text-slate-400">Bu borsada yalnızca fiyat takibi yapılır.</p>
        )}
      </section>

      {tradeDialog}
    </div>
  );
}

function TradeDialog({ quote, held, onClose, setNotice }: { quote: StockQuoteDto; held: number; onClose: () => void; setNotice: (notice: Notice) => void }) {
  const queryClient = useQueryClient();
  const [mode, setMode] = useState<TradeMode>('buy');
  const [amount, setAmount] = useState('');
  const wholeOnly = !quote.tradingSymbol.endsWith('USDT');
  const quantity = Number(amount);
  const valid = isValidQuantity(quantity, wholeOnly);
  const estimate = estimateTrade(mode, valid ? quantity : 0, quote.priceUsdt);

  const trade = useMutation({
    mutationFn: () => executeTrade(mode, { symbol: quote.tradingSymbol, amount: quantity, requestedPrice: quote.priceUsdt }),
    onSuccess: async (result) => {
      setNotice({ type: result.isSuccess ? 'success' : 'error', message: result.message });
      if (result.isSuccess) {
        await Promise.all([
          queryClient.invalidateQueries({ queryKey: ['wallet'] }),
          queryClient.invalidateQueries({ queryKey: ['transactions'] }),
          queryClient.invalidateQueries({ queryKey: ['portfolio-summary'] }),
          queryClient.invalidateQueries({ queryKey: ['portfolio-history'] })
        ]);
        onClose();
      }
    },
    onError: (error) => setNotice({ type: 'error', message: error instanceof Error ? error.message : 'İşlem başarısız oldu.' })
  });

  return (
    <div className="fixed inset-0 z-50 grid place-items-center bg-black/70 p-4 backdrop-blur-sm" role="dialog" aria-modal="true" aria-label={`${displaySymbol(quote.symbol)} işlemi`}>
      <div className="w-full max-w-md rounded-2xl border border-line bg-panel p-6 shadow-2xl">
        <div className="mb-4 flex items-start justify-between">
          <div>
            <h2 className="text-xl font-black text-white">{displaySymbol(quote.symbol)}</h2>
            <p className="text-sm text-slate-400">{quote.name}</p>
          </div>
          <button onClick={onClose} aria-label="Kapat" className="grid min-h-[40px] min-w-[40px] place-items-center rounded-xl border border-line hover:bg-white/10"><X size={20} /></button>
        </div>

        <div className="mb-4 grid grid-cols-2 gap-2">
          {(['buy', 'sell'] as const).map((value) => (
            <button key={value} onClick={() => setMode(value)} className={`min-h-[44px] rounded-xl font-black ${mode === value ? (value === 'buy' ? 'bg-accent text-ink' : 'bg-danger-600 text-white') : 'border border-line text-slate-300'}`}>
              {value === 'buy' ? 'Al' : 'Sat'}
            </button>
          ))}
        </div>

        <dl className="mb-4 space-y-1 text-sm">
          <div className="flex justify-between"><dt className="text-slate-400">Güncel fiyat</dt><dd className="font-bold text-white">{formatQuotePrice(quote.price, quote.currency)}</dd></div>
          <div className="flex justify-between"><dt className="text-slate-400">USDT karşılığı</dt><dd className="font-bold text-white">{quote.priceUsdt.toFixed(4)} USDT</dd></div>
          <div className="flex justify-between"><dt className="text-slate-400">Portföyünüzde</dt><dd className="font-bold text-white">{held} adet</dd></div>
        </dl>

        <label className="block">
          <span className="mb-1 block text-sm font-bold uppercase tracking-wider text-slate-400">Adet</span>
          <input
            type="number"
            min="0"
            step={wholeOnly ? 1 : 'any'}
            value={amount}
            onChange={(event) => setAmount(event.target.value)}
            aria-label="Adet"
            className="min-h-[48px] w-full rounded-xl border border-line bg-panelSoft px-4 text-lg font-bold text-white outline-none focus:border-accent"
          />
        </label>
        {wholeOnly && <p className="mt-1 text-xs text-slate-400">Hisseler yalnızca tam adet olarak alınıp satılır.</p>}

        <dl className="mt-4 space-y-1 border-t border-line pt-4 text-sm">
          <div className="flex justify-between"><dt className="text-slate-400">Tutar</dt><dd className="text-white">{estimate.gross.toFixed(2)} USDT</dd></div>
          <div className="flex justify-between"><dt className="text-slate-400">Komisyon (%0,1)</dt><dd className="text-white">{estimate.fee.toFixed(2)} USDT</dd></div>
          <div className="flex justify-between text-base font-black"><dt className="text-slate-300">{mode === 'buy' ? 'Toplam ödenecek' : 'Toplam alacak'}</dt><dd className="text-white">{estimate.total.toFixed(2)} USDT</dd></div>
        </dl>

        <button
          disabled={!valid || trade.isPending || (mode === 'sell' && quantity > held)}
          onClick={() => trade.mutate()}
          className={`mt-5 min-h-[52px] w-full rounded-2xl text-lg font-black disabled:cursor-not-allowed disabled:opacity-50 ${mode === 'buy' ? 'bg-accent text-ink' : 'bg-danger-600 text-white'}`}
        >
          {trade.isPending ? 'Gönderiliyor…' : mode === 'buy' ? 'Satın Al' : 'Sat'}
        </button>
        <p className="mt-3 text-xs text-slate-400">Bu bir demo hesaptır; işlemler sanal USDT bakiyenizle yapılır. Fiyat gecikmeli olabilir ve piyasa kapalıyken son fiyat kullanılır.</p>
      </div>
    </div>
  );
}
