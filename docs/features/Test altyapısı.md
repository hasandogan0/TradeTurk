---
tags: [tradeturk, ozellik, test]
durum: tamamlandı
katman: tests
guncelleme: 2026-12-06
---
# Test altyapısı

xUnit + FluentAssertions + `WebApplicationFactory`. Hiçbir test gerçek Binance'e çıkmaz.

## Projeler
- **`TRadeTurk.UnitTests`** — asıl birim testler:
  - Domain: `Asset`, `Order`, `Wallet`, `AuditLog`, `PortfolioSnapshot`
  - Application: alım/satım handler'ları, validator'lar, sorgular
  - Infrastructure: `BinanceProxyService` (önbellek, yedek fiyat), fiyat sağlayıcı stratejileri
  - Yardımcılar: `InMemoryRepository`, `NoOpUnitOfWork`
- **`TRadeTurk.IntegrationTests`** — uçtan uca API testleri: Trade, Order, Portfolio, Market, Security (refresh/logout), AuditLog.
- `Application.Tests`, `Domain.Tests`, `Infrastructure.Tests`, `WebAPI.Tests` — yalnızca şablon `Test1` içeriyor (boş iskelet).

## Entegrasyon test düzeni (`TestWebApplicationFactory`)
- Veritabanı: bellek içi **SQLite** (PostgreSQL yerine) → bu yüzden `Program.cs` SQLite'ta migration çalıştırmaz.
- Tüm `IHostedService`'ler kaldırılır (işçiler çalışmaz).
- `IPriceProviderContext` ve `IMarketDataService` deterministik sahtelerle değiştirilir.
- Yetkili uçlar gerçek giriş akışından alınan JWT ile test edilir; kullanıcıya ait veriler `/me` uçlarıyla doğrulanır.

## Öne çıkan senaryolar
Kayıt cüzdan + kart üretir · piyasa emri anında gerçekleşir · limit emir bekler ve iptal edilebilir · yetersiz bakiye emri engeller · dolmuş emir iptal edilemez · kullanıcı başkasının emrini göremez · logout refresh token'ı iptal eder · denetim kaydı oluşur.

## Dikkat
- PostgreSQL'e özgü davranışlar (`xmin` eşzamanlılığı) SQLite'ta test edilemez; bunun için Testcontainers ile PostgreSQL'e karşı bir test eklenebilir.
- Bekleyen emir işçisi ve snapshot işçisi için otomatik test yok.

## Komutlar
```powershell
dotnet build TRadeTurk.slnx --no-restore
dotnet test TRadeTurk.slnx --no-build --no-restore
cd frontend; npm run build
```

## Kaynak
`tests/*`, `docs/testing.md`

## İlgili
- [[Binance proxy ve fiyat sağlayıcı]]
- [[Docker, CI-CD ve Render]]

← [[TradeTurk Özellikler]]
