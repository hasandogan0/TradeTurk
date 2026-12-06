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
- `BinanceDataWorker` desteklenen tüm ticker'ları çeker ve her sembol için iki olay yayınlar:
  - `ReceivePriceUpdate(symbol, price)`
  - `ReceiveTickerUpdate(ticker)`
- Çekim aralığı Binance sınırlarını gözetmek için **2–3 dakikada bir** rastgeledir; hata olursa 1 dk beklenir.
- **Redis backplane**: `AddSignalR().AddStackExchangeRedis(...)`, kanal öneki `tradeturk-signalr`. Bağlantı `ConnectionStrings:Redis` → `Redis:ConnectionString` → `localhost:6379` sırasıyla okunur.
- **Frontend**: `HubConnectionBuilder` + `withAutomaticReconnect`. Durum etiketi "Canlı Veri Bağlı / Bağlanıyor... / Bağlantı Hatası". Ayrıca ticker'lar 30 sn'de bir REST ile de yenilenir (yedek).
- Fiyat değişince eski fiyat saklanır; arayüz yukarı/aşağı renk animasyonu için kullanır.

## Dikkat
- Hub herkese açıktır (kimlik doğrulaması yok) ve `Clients.All` ile yayın yapar; fiyatlar için sorun değil ama kullanıcıya özel veri bu kanaldan gönderilmemeli → bkz. [[Bildirimler]].

## Kaynak
`BackgroundJobs/BinanceDataWorker.cs`, `Hubs/PriceHub.cs`, `WebAPI/Program.cs`, `frontend/src/App.tsx`

## İlgili
- [[Piyasa verileri]]
- [[Binance proxy ve fiyat sağlayıcı]]
- [[Web arayüzü]]

← [[TradeTurk Özellikler]]
