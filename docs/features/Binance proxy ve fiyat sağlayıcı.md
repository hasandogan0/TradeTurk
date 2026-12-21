---
tags: [tradeturk, ozellik, piyasa, tasarim-deseni]
durum: tamamlandı
katman: Infrastructure
guncelleme: 2026-12-06
---
# Binance proxy ve fiyat sağlayıcı

Binance çağrılarını koruyan **Proxy Pattern** ve fiyat kaynağını yapılandırmayla değiştiren **Strategy Pattern**.

## Proxy (`BinanceProxyService`)
- Gerçek istekleri yapan `BinanceService` doğrudan kullanılmaz; arada proxy vardır. Varsayılan adres `data-api.binance.vision/api/v3/`.
- **Önbellek**: tekil fiyat 30 sn, ticker 20 sn, toplu ticker listesi 20 sn.
- **Son iyi değer**: başarılı her fiyat/ticker 10 dk boyunca ayrıca saklanır; Binance hata verirse bu değer döner.
- **Demo yedek**: son iyi değer de yoksa koddaki sabit demo fiyatlar (ör. BTC 106.500) ve sembolden türetilen deterministik demo ticker döner.
- **İstek aralığı**: statik `SemaphoreSlim` ile Binance çağrıları sıraya alınır, her çağrıdan sonra ~250 ms beklenir.
- Önbellek katmanı için bkz. [[Önbellek (Redis)]].

## Strategy
- `IPriceProviderStrategy` → `BinancePriceProviderStrategy` ("Binance") ve `MockPriceProviderStrategy` ("Mock").
- `PriceProviderContext` aktif sağlayıcıyı `PriceProvider:Active` ayarından seçer; bulunamazsa Binance'e düşer.
- Emirler ve Al / Sat yalnızca canlı fiyatla gerçekleşir. `PriceProvider:AllowDemoTrades` (varsayılan `false`, yalnızca `appsettings.Development.json`'da `true`) piyasa işlemlerinde demo fiyata izin verir; bekleyen emirlerde demo fiyat hiçbir ortamda kullanılmaz.
- Mock sağlayıcı sabit fiyat verir (ör. BTC 65.000); bilinmeyen sembolde 100. Testler bu sayede gerçek Binance'e çıkmaz → [[Test altyapısı]].

## Kaynak
`Services/BinanceProxyService.cs`, `Services/BinanceService.cs`, `Services/PriceProviderContext.cs`, `Services/*PriceProviderStrategy.cs`

## İlgili
- [[Piyasa verileri]]
- [[Mimari ve CQRS]]

← [[TradeTurk Özellikler]]
