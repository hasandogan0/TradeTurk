# TRadeTurk – Yapılan Geliştirmeler

Bu belge, repodaki kod ve 35 commit'lik git geçmişi taranarak hazırlanmıştır (tarama tarihi: 2 Aralık 2026). Uygulamada şu anda bulunan özellikleri ve bunların hangi geliştirme adımlarıyla eklendiğini özetler.

## 1. Genel Bakış

TRadeTurk, .NET 10 tabanlı backend ve React + TypeScript frontend'den oluşan bir **demo kripto alım-satım (paper trading) platformudur**. Kullanıcılar kayıt olduklarında 50.000 USDT'lik demo cüzdan ve sanal kart alır; Binance'ten gelen canlı fiyatlarla piyasa/limit/stop-loss/take-profit emirleri verebilir, portföy geçmişini izleyebilir.

| Katman | İçerik |
|---|---|
| `TRadeTurk.Domain` | Entity'ler (`User`, `Wallet`, `Card`, `Asset`, `Order`, `Transaction`, `RefreshToken`, `AuditLog`, `PortfolioSnapshot`), enum'lar, `CeilingStrategy` / `FloorStrategy` |
| `TRadeTurk.Application` | MediatR ile CQRS komut/sorguları, DTO'lar, FluentValidation doğrulayıcıları, `ValidationBehavior` pipeline'ı |
| `TRadeTurk.Infrastructure` | EF Core + SQL Server, Generic Repository + Unit of Work, Binance servisleri, cache, JWT/refresh token, audit log, arka plan işçileri, SignalR hub |
| `TRadeTurk.WebAPI` | Controller'lar, özel JWT kimlik doğrulama handler'ı, global hata middleware'i, CORS, rate limiting, Swagger |
| `frontend` | React 19, Vite 7, TanStack Query, Tailwind, Zod, SignalR istemcisi |

## 2. Mimari ve Tasarım Desenleri

- **Clean Architecture**: Bağımlılık yönü `Domain ← Application ← Infrastructure / WebAPI`. Domain katmanı EF Core, JWT veya SignalR'a bağımlı değil.
- **CQRS + MediatR**: Her işlem ayrı bir Command/Query ve Handler olarak yazılmış (`Features/Auth`, `Orders`, `Assets`, `Wallets`, `Portfolio`, `Markets`, `Prices`, `Users`, `Transactions`).
- **Pipeline doğrulama**: `ValidationBehavior<,>` tüm isteklerde FluentValidation kurallarını çalıştırıyor.
- **Repository + Unit of Work**: `GenericRepository<T>` ve `UnitOfWork`; eşzamanlılık çakışmaları (`DbUpdateConcurrencyException`) kullanıcı dostu mesaja çevriliyor.
- **İyimser eşzamanlılık**: `Wallet` gibi entity'lerde `RowVersion` sütunu.
- **Strategy Pattern**: `IPriceProviderStrategy` → `BinancePriceProviderStrategy`, `MockPriceProviderStrategy`; `PriceProviderContext` yapılandırmaya (`PriceProvider:Active`) göre seçim yapıyor. Domain'de ayrıca `ITradingStrategy` (`CeilingStrategy`, `FloorStrategy`).
- **Proxy Pattern**: `BinanceProxyService`, gerçek `BinanceService` önünde önbellek, istek aralığı (semaphore + 250 ms), "son iyi fiyat" yedeği ve deterministik demo fiyat yedeği sağlıyor.
- **Factory**: `VirtualCardFactory`, kriptografik rastgele kart numarası üretiyor; CVV hash'lenerek saklanıyor.

## 3. Özellikler

### 3.1 Kimlik Doğrulama ve Kullanıcı
- Kayıt, giriş, refresh, çıkış uç noktaları (`/api/auth/*`).
- HMAC-SHA256 imzalı, 15 dakika ömürlü JWT access token (issuer/audience/exp kontrolü, sabit zamanlı imza karşılaştırması).
- 14 gün ömürlü refresh token; veritabanında **SHA-256 hash** olarak saklanıyor, her yenilemede **rotasyon** yapılıyor, çıkışta iptal ediliyor.
- Şifreler ASP.NET Core Identity `PasswordHasher` (PBKDF2) ile hash'leniyor.
- Profil görüntüleme/güncelleme ve şifre değiştirme (`/api/users/me`, `/api/users/me/password`).
- Kayıt ve giriş doğrulayıcıları; Türkçe, kullanıcı dostu hata mesajları.

### 3.2 Cüzdan ve Sanal Kart
- Kayıtta otomatik **50.000 USDT** demo bakiye.
- Maskelenmiş sanal kart (`**** **** **** 1234`) ile cüzdan detay ekranı.
- Kullanıcı kaynakları `/me` uç noktaları üzerinden, token'daki kullanıcı kimliğiyle sunuluyor.

### 3.3 Piyasa Verisi
- 15 desteklenen sembol: BTC, ETH, BNB, SOL, XRP, ADA, DOGE, AVAX, DOT, LINK, MATIC, LTC, TRX, ATOM, NEAR (USDT pariteleri).
- `/api/markets/symbols`, `/api/markets/tickers`, `/api/prices/{symbol}`.
- Binance `data-api.binance.vision` üzerinden 24 saatlik ticker verisi.
- **Redis dağıtık önbellek**, Redis erişilemezse otomatik **in-memory** yedeğe düşüş (`RedisCacheService` → `InMemoryCacheService`).

### 3.4 Alım-Satım ve Emirler
- Anlık alım/satım (`/api/trade/buy`, `/api/trade/sell`) – %0,1 komisyon ve simüle kayma (slippage).
- Gelişmiş emirler (`/api/orders`): **MARKET, LIMIT, STOP_LOSS, TAKE_PROFIT**; açık emirler, emir geçmişi, emir detayı ve bekleyen emir iptali.
- `PendingOrderWorker` her 30 saniyede bekleyen emirleri kontrol edip tetiklenenleri gerçekleştiriyor ve SignalR ile bildirim gönderiyor.
- Emir sorgularında kullanıcı sahipliği kontrolü (`o.UserId == userId`).

### 3.5 Portföy
- Portföy özeti (`/api/portfolio/summary/me`).
- `PortfolioSnapshotWorker` 5 dakikada bir portföy değeri anlık görüntüsü kaydediyor.
- Tarihsel özsermaye eğrisi (`/api/portfolio/history/me?range=1D|7D|1M|3M|1Y`).
- İşlem geçmişi (`/api/transactions/me`).

### 3.6 Gerçek Zamanlı İletişim
- SignalR `PriceHub` (`/priceHub`): `ReceivePriceUpdate`, `ReceiveTickerUpdate`, `ReceiveNotification` olayları.
- Yatay ölçekleme için **Redis backplane** (`tradeturk-signalr` kanal öneki).
- `BinanceDataWorker` periyodik olarak ticker'ları yayınlıyor.

### 3.7 Güvenlik Sertleştirmeleri ve Denetim
- **Audit log**: kayıt, giriş, çıkış, şifre değişikliği, alım/satım, emir oluşturma/iptal işlemleri IP ve User-Agent ile `AuditLogs` tablosuna yazılıyor.
- IP bazlı global **rate limiting** (dakikada 120 istek, aşımda 429).
- Global `ExceptionHandlingMiddleware`: doğrulama hataları 400, yetki hataları 401, diğerleri 500 ve standart JSON gövdesi.
- CORS yalnızca tanımlı frontend origin'lerine izin veriyor.
- Production'da HTTPS yönlendirmesi; Swagger sadece Development'ta.

### 3.8 Frontend
- React + TypeScript ile tek sayfalık "premium" trading paneli.
- TradingView grafiği, çoklu piyasa izleme listesi, arama (kripto piyasa arama deneyimi iyileştirildi – PR #1).
- Emir formu, açık emirler/geçmiş, cüzdan, varlıklar, işlemler, portföy kartları.
- Zod ile istemci tarafı form doğrulama; axios interceptor ile otomatik token yenileme.
- Mobil uyumlu tasarım ve alt navigasyon; tipografi ölçeği normalize edildi.

### 3.9 DevOps
- API ve frontend için **Dockerfile**'lar; `docker-compose.yml` ile Redis + SQL Server 2022 + API + frontend (nginx).
- SQL Server kullanılıyorsa başlangıçta otomatik **EF Core migration**.
- **CI** (GitHub Actions): .NET restore/build/test + frontend `npm ci` ve build.
- **CD**: `v*.*.*` etiketlerinde Docker imajını GHCR'a gönderme ve otomatik GitHub Release.

### 3.10 Testler ve Dokümantasyon
- `TRadeTurk.UnitTests`: Domain (Asset, Order, Wallet, AuditLog, PortfolioSnapshot), Application (trade handler'ları, sorgu/doğrulayıcılar), Infrastructure (fiyat sağlayıcı, Binance proxy) – yaklaşık 34 test.
- `TRadeTurk.IntegrationTests`: `WebApplicationFactory` ile auth, trade, order, portfolio, market, audit log ve güvenlik uç noktaları – yaklaşık 21 test. Gerçek Binance çağrısı yapılmıyor.
- Dokümanlar: `README.md`, `docs/architecture.md`, `docs/api-endpoints.md`, `docs/testing.md`, `docs/kullanim-kilavuzu.md`.

## 4. Geliştirme Kronolojisi (git geçmişi)

| Aşama | Öne çıkan commit'ler |
|---|---|
| Temel | İlk commit; `CeilingStrategy` ve ilk veritabanı migration'ı |
| Uygulama katmanı | FluentValidation ve iş kuralı kalkanı; global exception middleware |
| Gerçek zamanlı | SignalR ile canlı fiyat güncellemeleri |
| Dokümantasyon | Kapsamlı README |
| Piyasa verisi | Varlık doğrulama, Binance API önbellekli proxy, temel web arayüzü |
| Trade | Gerçek CQRS trade uç noktaları |
| Testler | Domain/Application/Infrastructure unit testleri; WebAPI entegrasyon testleri |
| Frontend | React + TypeScript trading paneli; frontend bağlantısı için servis/env yapılandırması |
| Ürünleştirme | Kimlik doğrulamalı cüzdan + trade akışı; auth form hataları; rowversion migration düzeltmesi; CORS ve local API düzeltmeleri |
| Tasarım | Tipografi normalizasyonu ve küçültme; çoklu piyasa premium dashboard; mobil uyum |
| Güvenlik | Audit log ve güvenlik sertleştirmesi; order/audit/snapshot test kapsamı |
| İyileştirme | Kripto piyasa aramasının iyileştirilmesi (PR #1), kullanım kılavuzu |
| Altyapı | SQL Server'a koşullu migration; Redis cache (in-memory yedekli); SignalR Redis backplane; Docker CD workflow'u |

## 5. Güvenlik Sertleştirmesi (Aralık 2026)

Tarama sonrası tespit edilen açıklar kapatıldı: yetkisiz veri erişimi (IDOR) uç noktaları kaldırıldı, SignalR hub'ı sunucudan istemciye tek yönlü hale getirildi, JWT altyapısı `JwtBearer`'a taşındı ve varsayılan secret kaldırıldı, refresh token HttpOnly cookie'ye taşındı, hesap kilitleme ve token yeniden kullanım tespiti eklendi, bekleyen emirler için bakiye rezervasyonu yapıldı, kart numarası yalnızca son 4 hane olarak saklanıyor, audit log atomik yazılıyor ve arka plan işleri dağıtık kilitle tek instance'ta çalışıyor. Ayrıntılar: [guvenlik-aciklari-ve-iyilestirmeler.md](guvenlik-aciklari-ve-iyilestirmeler.md).
