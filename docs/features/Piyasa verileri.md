---
tags: [tradeturk, ozellik, piyasa]
durum: tamamlandı
katman: Application
guncelleme: 2026-12-06
---
# Piyasa verileri

Desteklenen kripto çiftlerinin listesi, 24 saatlik ticker bilgisi ve tekil canlı fiyat uçları.

## Desteklenen semboller
`BTCUSDT`, `ETHUSDT`, `BNBUSDT`, `SOLUSDT`, `XRPUSDT`, `ADAUSDT`, `DOGEUSDT`, `AVAXUSDT`, `DOTUSDT`, `LINKUSDT`, `MATICUSDT`, `LTCUSDT`, `TRXUSDT`, `ATOMUSDT`, `NEARUSDT` (15 adet, `MarketSymbols.Supported`).

## Uçlar
- `GET /api/markets/symbols` → desteklenen sembol listesi.
- `GET /api/markets/tickers` → her sembol için fiyat, 24s değişim yüzdesi, 24s en yüksek/en düşük ve 24s hacim.
- `GET /api/prices/{symbol}` → tek sembolün anlık fiyatı ve alınma zamanı (UTC). Kimlik gerektirmez.

## Ayrıntılar
- Ticker'lar `IMarketDataService` üzerinden gelir; gerçek uygulaması [[Binance proxy ve fiyat sağlayıcı]] içindeki proxy'dir.
- Sonuç her zaman desteklenen sembol sırasındadır; Binance'te bulunamayan sembol için demo ticker üretilir.
- Sembol beyaz listesi **her yerde** zorunlu: fiyat sorgusu (`GetLivePriceQueryValidator`), anlık alım/satım ve emir oluşturma; desteklenmeyen sembol Binance'e hiç gitmez. Binance URL'sine giden sembol encode edilir.
- Emir oluştururken desteklenmeyen sembol `Desteklenmeyen market sembolu.` ile reddedilir → [[Gelişmiş emirler]].

## Kaynak
`Common/MarketSymbols.cs`, `Features/Markets/Queries/*`, `Features/Prices/Queries/*`, `Controllers/MarketsController.cs`, `Controllers/PricesController.cs`

## İlgili
- [[Canlı fiyat akışı]]
- [[Web arayüzü]] (watchlist, ticker şeridi)

← [[TradeTurk Özellikler]]
