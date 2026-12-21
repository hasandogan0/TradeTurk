import { useQuery } from '@tanstack/react-query';
import { AlertCircle, Globe2, Loader2, Search } from 'lucide-react';
import { useState } from 'react';
import { getExchangeQuotes, getExchanges } from './api';
import { filterQuotes, formatChange, formatQuotePrice, formatVolume, sortQuotes, type QuoteSort } from './marketUtils';

const sortOptions: [QuoteSort, string][] = [
  ['symbol', 'Sembol'],
  ['change', 'Değişim'],
  ['price', 'Fiyat'],
  ['volume', 'Hacim']
];

export function MarketsPage() {
  const [exchangeCode, setExchangeCode] = useState('BIST');
  const [search, setSearch] = useState('');
  const [sort, setSort] = useState<QuoteSort>('volume');

  const exchangesQuery = useQuery({ queryKey: ['exchanges'], queryFn: getExchanges, staleTime: 5 * 60_000 });
  const quotesQuery = useQuery({
    queryKey: ['exchange-quotes', exchangeCode],
    queryFn: () => getExchangeQuotes(exchangeCode),
    refetchInterval: 30_000
  });

  const exchange = exchangesQuery.data?.find((item) => item.code === exchangeCode);
  const quotes = sortQuotes(filterQuotes(quotesQuery.data ?? [], search), sort);

  return (
    <div className="space-y-6">
      <div>
        <h1 className="flex items-center gap-3 text-2xl font-black text-white"><Globe2 className="text-accent" /> Borsalar</h1>
        <p className="mt-1 text-sm text-slate-400">Borsa seçin, şirketleri canlı fiyatlarıyla görün. Veriler 30 saniyede bir yenilenir; hisse verileri gecikmeli olabilir.</p>
      </div>

      <div className="flex flex-wrap gap-3" role="tablist" aria-label="Borsalar">
        {(exchangesQuery.data ?? []).map((item) => (
          <button
            key={item.code}
            role="tab"
            aria-selected={item.code === exchangeCode}
            onClick={() => { setExchangeCode(item.code); setSearch(''); }}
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
          <div className="p-8 text-center text-amber-200"><AlertCircle className="mx-auto mb-2" /> Veriler alınamadı. Biraz sonra tekrar deneyin.</div>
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
                </tr>
              </thead>
              <tbody>
                {quotes.map((quote) => (
                  <tr key={quote.symbol} className="border-t border-line/60 hover:bg-white/[0.03]">
                    <td className="px-4 py-3 font-black text-white">{quote.symbol}</td>
                    <td className="px-4 py-3 text-slate-300">{quote.name}</td>
                    <td className="px-4 py-3 text-right font-bold text-white">{formatQuotePrice(quote.price, quote.currency)}</td>
                    <td className={`px-4 py-3 text-right font-bold ${quote.changePercent >= 0 ? 'text-emerald-400' : 'text-rose-400'}`}>{formatChange(quote.changePercent)}</td>
                    <td className="px-4 py-3 text-right text-sm text-slate-400">{formatQuotePrice(quote.low, quote.currency)} – {formatQuotePrice(quote.high, quote.currency)}</td>
                    <td className="px-4 py-3 text-right text-slate-300">{formatVolume(quote.volume)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
        {exchange && !exchange.supportsTrading && (
          <p className="border-t border-line p-3 text-xs text-slate-400">Bu borsada yalnızca fiyat takibi yapılır; alım-satım şu an yalnızca kripto için açıktır.</p>
        )}
      </section>
    </div>
  );
}
