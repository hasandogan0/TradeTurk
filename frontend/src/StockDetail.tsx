import { useQuery } from '@tanstack/react-query';
import { ArrowLeft, Loader2 } from 'lucide-react';
import { useState, type PointerEvent } from 'react';
import { getStockHistory } from './api';
import { displaySymbol, formatChange, formatQuotePrice, formatVolume, rangeChange } from './marketUtils';
import type { AssetDto, StockHistoryDto, StockHistoryRange, StockQuoteDto } from './types';

const ranges: [StockHistoryRange, string][] = [
  ['1D', '1G'], ['1W', '1H'], ['1M', '1A'], ['6M', '6A'], ['1Y', '1Y'], ['5Y', '5Y']
];

const rangeLabels: Record<StockHistoryRange, string> = {
  '1D': 'bugün', '1W': 'son 1 hafta', '1M': 'son 1 ay', '6M': 'son 6 ay', '1Y': 'son 1 yıl', '5Y': 'son 5 yıl'
};

type Props = {
  exchangeCode: string;
  exchangeName: string;
  quote: StockQuoteDto;
  asset?: AssetDto;
  canTrade: boolean;
  onBack: () => void;
  onTrade: () => void;
};

export function StockDetail({ exchangeCode, exchangeName, quote, asset, canTrade, onBack, onTrade }: Props) {
  const isCrypto = exchangeCode === 'CRYPTO';
  const [range, setRange] = useState<StockHistoryRange>('1D');
  const historyQuery = useQuery({
    queryKey: ['stock-history', exchangeCode, quote.symbol, range],
    queryFn: () => getStockHistory(exchangeCode, quote.symbol, range),
    enabled: !isCrypto,
    staleTime: 60_000,
    refetchInterval: range === '1D' ? 60_000 : false
  });
  const history = historyQuery.data;
  const change = history ? rangeChange(history) : null;
  const held = asset?.amount ?? 0;
  const profit = asset ? (quote.priceUsdt - asset.averageCost) * held : 0;
  const price = (value: number) => formatQuotePrice(value, quote.currency);

  return (
    <div className="space-y-6">
      <button onClick={onBack} className="flex min-h-[44px] items-center gap-2 rounded-xl border border-line px-4 text-sm font-bold text-slate-300 transition hover:bg-white/[0.06]">
        <ArrowLeft size={18} /> Listeye dön
      </button>

      <section className="overflow-hidden rounded-2xl border border-line bg-panel shadow-2xl">
        <div className="flex flex-wrap items-start justify-between gap-4 border-b border-line p-5 sm:p-6">
          <div className="min-w-0">
            <h1 className="text-2xl font-black text-white sm:text-3xl">{displaySymbol(quote.symbol)}</h1>
            <p className="text-sm text-slate-400">{quote.name} · {exchangeName}</p>
            <div className="mt-3 flex flex-wrap items-baseline gap-x-3">
              <span className="text-3xl font-black text-white sm:text-4xl">{price(quote.price)}</span>
              <span className={`text-lg font-black ${quote.changePercent >= 0 ? 'text-accent' : 'text-danger'}`}>{formatChange(quote.changePercent)}</span>
              <span className="text-sm text-slate-400">günlük</span>
            </div>
          </div>
          {canTrade && (
            <button disabled={quote.priceUsdt <= 0} onClick={onTrade} className="min-h-[48px] rounded-2xl bg-accent px-8 text-lg font-black text-ink transition hover:bg-accent/90 disabled:cursor-not-allowed disabled:opacity-50">Al / Sat</button>
          )}
        </div>

        {isCrypto ? (
          <iframe
            title={`${displaySymbol(quote.symbol)} grafiği`}
            src={`https://s.tradingview.com/widgetembed/?symbol=${encodeURIComponent(`BINANCE:${quote.symbol}`)}&interval=60&theme=dark&style=1&timezone=Etc%2FUTC&hideideas=1&studies=[]&withdateranges=1&saveimage=0`}
            className="h-[420px] w-full border-0"
          />
        ) : (
          <div className="p-5 sm:p-6">
            <div className="mb-4 flex flex-wrap items-center justify-between gap-3">
              <div className="flex gap-1" role="group" aria-label="Grafik aralığı">
                {ranges.map(([value, label]) => (
                  <button key={value} aria-pressed={range === value} aria-label={rangeLabels[value]} onClick={() => setRange(value)} className={`min-h-[40px] min-w-[44px] rounded-xl px-2 text-sm font-bold ${range === value ? 'bg-accent/15 text-accent' : 'text-slate-400 hover:bg-white/[0.06]'}`}>{label}</button>
                ))}
              </div>
              {change !== null && <span className="text-sm text-slate-400"><strong className={change >= 0 ? 'text-accent' : 'text-danger'}>{formatChange(change)}</strong> {rangeLabels[range]}</span>}
            </div>
            <div className="grid h-[300px] sm:h-[360px]">
              {historyQuery.isLoading ? <Loader2 aria-label="Grafik yükleniyor" className="m-auto animate-spin text-slate-400" />
                : history && history.points.length > 1 ? <PriceChart key={range} history={history} up={(change ?? 0) >= 0} />
                : <p className="m-auto text-center text-slate-400">Grafik verisi şu anda alınamadı. Biraz sonra tekrar deneyin.</p>}
            </div>
          </div>
        )}
      </section>

      <div className="grid grid-cols-1 gap-6 lg:grid-cols-2">
        <InfoCard title="Piyasa bilgisi" rows={[
          ['Gün aralığı', `${price(quote.low)} – ${price(quote.high)}`],
          ...(history?.fiftyTwoWeekLow && history.fiftyTwoWeekHigh ? [['52 hafta aralığı', `${price(history.fiftyTwoWeekLow)} – ${price(history.fiftyTwoWeekHigh)}`] as [string, string]] : []),
          ['Hacim', formatVolume(quote.volume)],
          ['USDT karşılığı', quote.priceUsdt > 0 ? `${quote.priceUsdt.toFixed(4)} USDT` : 'Kur alınamadı']
        ]} />
        <InfoCard title="Portföyünüz" rows={held > 0 && asset ? [
          ['Adet', String(held)],
          ['Ortalama maliyet', `${asset.averageCost.toFixed(4)} USDT`],
          ...(quote.priceUsdt > 0 ? [
            ['Güncel değer', `${(held * quote.priceUsdt).toFixed(2)} USDT`],
            ['Kâr / zarar', `${profit >= 0 ? '+' : ''}${profit.toFixed(2)} USDT`, profit >= 0 ? 'text-accent' : 'text-danger']
          ] as [string, string, string?][] : [])
        ] : []} empty="Bu varlıktan portföyünüzde yok." />
      </div>
      {!isCrypto && <p className="text-xs text-slate-400">Hisse verileri gecikmeli olabilir.</p>}
    </div>
  );
}

function InfoCard({ title, rows, empty }: { title: string; rows: [string, string, string?][]; empty?: string }) {
  return (
    <section className="rounded-2xl border border-line bg-panel p-5 sm:p-6">
      <h2 className="mb-4 text-lg font-black text-white">{title}</h2>
      {rows.length === 0 ? <p className="text-slate-400">{empty}</p> : (
        <dl className="space-y-3">
          {rows.map(([label, value, tone]) => (
            <div key={label} className="flex justify-between gap-4"><dt className="text-slate-400">{label}</dt><dd className={`text-right font-bold ${tone ?? 'text-white'}`}>{value}</dd></div>
          ))}
        </dl>
      )}
    </section>
  );
}

/** Line chart over evenly spaced points, so nights and weekends leave no gaps. */
function PriceChart({ history, up }: { history: StockHistoryDto; up: boolean }) {
  const [hover, setHover] = useState<number | null>(null);
  const { points } = history;
  const baseline = history.range === '1D' ? history.previousClose ?? null : null;
  const values = [...points.map((point) => point.close), ...(baseline ? [baseline] : [])];
  const low = Math.min(...values);
  const high = Math.max(...values);
  const padding = (high - low || high * 0.01) * 0.08;
  const min = low - padding;
  const span = high + padding - min;
  const x = (index: number) => (index / (points.length - 1)) * 100;
  const y = (value: number) => 100 - ((value - min) / span) * 100;
  const line = points.map((point, index) => `${index ? 'L' : 'M'}${x(index).toFixed(3)} ${y(point.close).toFixed(3)}`).join('');
  const active = hover === null ? null : points[hover];
  const intraday = history.range === '1D' || history.range === '1W';
  const time = (value: string) => new Date(value).toLocaleString('tr-TR', history.range === '1D'
    ? { hour: '2-digit', minute: '2-digit' }
    : intraday ? { day: 'numeric', month: 'short', hour: '2-digit', minute: '2-digit' } : { day: 'numeric', month: 'short', year: 'numeric' });

  function onMove(event: PointerEvent<HTMLDivElement>) {
    const box = event.currentTarget.getBoundingClientRect();
    const ratio = Math.min(1, Math.max(0, (event.clientX - box.left) / box.width));
    setHover(Math.round(ratio * (points.length - 1)));
  }

  return (
    <div className={`flex min-w-0 flex-col ${up ? 'text-accent' : 'text-danger'}`}>
      <div className="flex min-h-0 flex-1 gap-3">
        <div className="relative min-w-0 flex-1 touch-pan-y" onPointerMove={onMove} onPointerDown={onMove} onPointerLeave={() => setHover(null)}>
          <svg viewBox="0 0 100 100" preserveAspectRatio="none" className="absolute inset-0 h-full w-full" role="img"
            aria-label={`Fiyat grafiği: ${formatQuotePrice(points[0].close, history.currency)} ile başladı, ${formatQuotePrice(points[points.length - 1].close, history.currency)} ile bitti`}>
            {[high, (high + low) / 2, low].map((value) => <line key={value} x1="0" x2="100" y1={y(value)} y2={y(value)} stroke="white" strokeOpacity="0.07" vectorEffect="non-scaling-stroke" />)}
            {baseline && <line x1="0" x2="100" y1={y(baseline)} y2={y(baseline)} stroke="white" strokeOpacity="0.35" strokeDasharray="4 4" vectorEffect="non-scaling-stroke" />}
            <path d={`${line}L100 100L0 100Z`} fill="currentColor" fillOpacity="0.1" />
            <path d={line} fill="none" stroke="currentColor" strokeWidth="2" strokeLinejoin="round" vectorEffect="non-scaling-stroke" />
          </svg>
          {active && hover !== null && (
            <>
              <div className="pointer-events-none absolute inset-y-0 w-px bg-white/30" style={{ left: `${x(hover)}%` }} />
              <div className="pointer-events-none absolute h-3 w-3 -translate-x-1/2 -translate-y-1/2 rounded-full border-2 border-panel bg-current" style={{ left: `${x(hover)}%`, top: `${y(active.close)}%` }} />
              <div className="pointer-events-none absolute top-0 whitespace-nowrap rounded-xl border border-line bg-panelSoft px-3 py-2 text-sm shadow-xl" style={x(hover) > 50 ? { right: `calc(${100 - x(hover)}% + 12px)` } : { left: `calc(${x(hover)}% + 12px)` }}>
                <div className="font-black text-white">{formatQuotePrice(active.close, history.currency)}</div>
                <div className="text-xs text-slate-400">{time(active.timeUtc)}</div>
              </div>
            </>
          )}
        </div>
        <div className="relative w-[72px] shrink-0 text-xs text-slate-400">
          {[high, (high + low) / 2, low].map((value) => <span key={value} className="absolute left-0 -translate-y-1/2" style={{ top: `${y(value)}%` }}>{formatQuotePrice(value, history.currency)}</span>)}
        </div>
      </div>
      <div className="mt-2 flex justify-between pr-[84px] text-xs text-slate-400">
        <span>{time(points[0].timeUtc)}</span>
        <span>{time(points[points.length - 1].timeUtc)}</span>
      </div>
      {baseline && <p className="mt-1 text-xs text-slate-400">Kesikli çizgi: önceki kapanış ({formatQuotePrice(baseline, history.currency)})</p>}
    </div>
  );
}
