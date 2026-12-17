---
tags: [tradeturk, ozellik, signalr, gercek-zamanli]
durum: tamamlandı
katman: Infrastructure
guncelleme: 2026-12-06
---
# Canlı fiyat akışı

SignalR ile fiyat ve ticker güncellemelerinin tarayıcıya itilmesi. Birden fazla API örneği için Redis backplane kullanılır.

## Ayrıntılar
- Hub adresi: `/priceHub` (`PriceHub`).
- **Yalnızca sunucudan istemciye**: hub'da istemcinin çağırabileceği hiçbir metot yok. Eski `SendPriceUpdate` (herkese sahte fiyat yayınlatan açık) kaldırıldı.
- **Kimlik**: bağlantı, access token'ı `access_token` query parametresiyle gönderir (yalnızca hub yolunda kabul edilir) ve JWT kullanıcı kimliğine eşlenir; böylece kullanıcıya özel bildirim gönderilebilir → [[Bildirimler]].
- `BinanceDataWorker` ticker'ları çeker ve herkese iki olay yayınlar:
  - `ReceivePriceUpdate(symbol, price)`
  - `ReceiveTickerUpdate(ticker)`
- Çekim aralığı **2–3 dakikada bir** rastgeledir; hata olursa 1 dk beklenir.
- **Redis backplane**: `AddSignalR().AddStackExchangeRedis(...)`, kanal öneki `tradeturk-signalr`.
- **Frontend**: `withAutomaticReconnect`; durum etiketi "Canlı Veri Bağlı / Bağlanıyor... / Bağlantı Hatası". Ticker'lar 30 sn'de bir REST ile de yenilenir (yedek). Bağlantı oturum açıldıktan sonra kurulur.

## Kaynak
`BackgroundJobs/BinanceDataWorker.cs`, `Hubs/PriceHub.cs`, `WebAPI/Program.cs`, `frontend/src/App.tsx`

## İlgili
- [[Piyasa verileri]]
- [[Binance proxy ve fiyat sağlayıcı]]
- [[Web arayüzü]]

← [[TradeTurk Özellikler]]
