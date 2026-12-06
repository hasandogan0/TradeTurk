---
tags: [tradeturk, ozellik, mimari]
durum: tamamlandı
katman: tümü
guncelleme: 2026-12-06
---
# Mimari ve CQRS

Temiz Mimari (Clean Architecture) + CQRS. Bağımlılık yönü içe doğrudur.

```text
Domain  <-  Application  <-  Infrastructure
                         <-  WebAPI
```

## Katmanlar
- **Domain**: varlıklar (`User`, `Wallet`, `Card`, `Asset`, `Transaction`, `Order`, `PortfolioSnapshot`, `RefreshToken`, `AuditLog`), enum'lar, [[İşlem stratejileri (Floor-Ceiling)]]. EF Core, JWT, SignalR bilmez. Varlıkların kurucuları ve metotları kendi kurallarını doğrular.
- **Application**: MediatR komut/sorgular (`Features/*`), DTO'lar, arayüzler (`IRepository`, `IUnitOfWork`, `ICacheService`, `IPriceProviderContext`...), `ValidationBehavior`.
- **Infrastructure**: EF Core, genel repository + `UnitOfWork`, [[Binance proxy ve fiyat sağlayıcı]], token servisleri, arka plan işçileri, SignalR hub.
- **WebAPI**: controller'lar, JWT handler, middleware, CORS, hız sınırı.

## Akış
`Controller → MediatR → Handler → Repository/UnitOfWork → DbContext`

Kullanıcı kimliği hiçbir zaman istek gövdesinden alınmaz; `/me` uçları JWT'den çıkarır (`ICurrentUserContext`).

## Desenler
- CQRS (komut/sorgu ayrımı), Repository + Unit of Work
- Strategy (fiyat sağlayıcı), Proxy (Binance)
- Pipeline Behavior (doğrulama)

## Ortak yapılar
- `DomainException`: iş kuralı hataları; middleware yalnızca bunların mesajını istemciye gönderir → [[Doğrulama, hata ve hız sınırı]].
- `TradingConstants`: komisyon oranı gibi paylaşılan sabitler.
- `Paging`: liste sorgularında sayfalama (varsayılan 50, en çok 100).
- `IDistributedLockService`: arka plan işçileri için dağıtık kilit → [[Bekleyen emir işçisi]].

## Özellik klasörleri
`Assets`, `Auth`, `Markets`, `Orders`, `Portfolio`, `Prices`, `Transactions`, `Users`, `Wallets`.

## Kaynak
`TRadeTurk.slnx`, `docs/architecture.md`, `WebAPI/Program.cs`

## İlgili
- [[Doğrulama, hata ve hız sınırı]]
- [[PostgreSQL ve eşzamanlılık]]

← [[TradeTurk Özellikler]]
