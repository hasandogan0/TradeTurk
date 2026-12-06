---
tags: [tradeturk, ozellik, test]
durum: tamamlandı
katman: tests
guncelleme: 2026-12-06
---
# Test altyapısı

xUnit + FluentAssertions + `WebApplicationFactory` (backend) ve Vitest (frontend). Hiçbir test gerçek Binance'e çıkmaz.

## Sayıları (birleşmiş dal)
**46 birim + 45 entegrasyon** (backend, hepsi geçiyor) ve frontend'de Vitest birim testleri.

## Projeler
- **`TRadeTurk.UnitTests`**:
  - Domain: `Asset`, `Order`, `Wallet`, `AuditLog`, `PortfolioSnapshot`
  - Application: alım/satım handler'ları, validator'lar, sorgular, `ProcessPendingOrders`
  - Infrastructure: `BinanceProxyService`, fiyat sağlayıcı stratejileri, giriş denemesi/kilit, güvenlik yapılandırması
  - Yardımcılar: `InMemoryRepository`, `NoOpUnitOfWork`
- **`TRadeTurk.IntegrationTests`**: Trade, Order, Portfolio, Market, Security (refresh/logout), **SecurityHardening**, AuditLog.
- **`frontend/src/api.test.ts`**: API istemcisi testleri (`npm test`).
- Eski boş `Domain/Application/Infrastructure/WebAPI.Tests` iskeletleri **kaldırıldı**.

## Entegrasyon test düzeni (`TestWebApplicationFactory`)
- Veritabanı: bellek içi **SQLite** (PostgreSQL yerine) → `Program.cs` SQLite'ta migration çalıştırmaz.
- Tüm `IHostedService`'ler kaldırılır.
- `IPriceProviderContext` ve `IMarketDataService` deterministik sahtelerle değiştirilir.
- Yetkili uçlar gerçek giriş akışından alınan JWT ile test edilir.

## Öne çıkan senaryolar
Kayıt cüzdan + kart üretir · piyasa emri anında gerçekleşir · limit emir bekler ve iptal edilebilir · yetersiz bakiye emri engeller · kullanıcı başkasının emrini/cüzdanını göremez (404) · refresh token yeniden kullanımı oturumları kapatır · logout token'ı iptal eder · giriş kilidi · denetim kaydı oluşur.

## Dikkat
- PostgreSQL'e özgü davranışlar (`xmin` eşzamanlılığı, `StoreOnlyCardLast4` SQL'i) SQLite'ta test edilemez; Testcontainers ile PostgreSQL'e karşı bir test eklenebilir.
- Snapshot işçisi için otomatik test yok.

## Komutlar
```powershell
dotnet build TRadeTurk.slnx --no-restore
dotnet test TRadeTurk.slnx --no-build --no-restore
cd frontend; npm test; npm run build
```

## Kaynak
`tests/*`, `frontend/src/api.test.ts`, `docs/testing.md`

## İlgili
- [[Binance proxy ve fiyat sağlayıcı]]
- [[Docker, CI-CD ve Render]]

← [[TradeTurk Özellikler]]
