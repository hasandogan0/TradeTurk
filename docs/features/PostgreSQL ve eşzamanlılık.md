---
tags: [tradeturk, ozellik, veritabani]
durum: devam ediyor
katman: Infrastructure
guncelleme: 2026-12-06
---
# PostgreSQL ve eşzamanlılık

Veritabanı SQL Server'dan **PostgreSQL**'e taşındı; iyimser eşzamanlılık (optimistic concurrency) için `xmin` sistem sütunu kullanılıyor.

## Ayrıntılar
- `UseNpgsql(DefaultConnection)`; uygulama açılışında migration otomatik uygulanır (SQLite sağlayıcısı hariç; testlerde atlanır).
- Tablolar: Users, Wallets, Cards, Assets, Transactions, Orders, PortfolioSnapshots, RefreshTokens, AuditLogs.
- **Migration zinciri** (PostgreSQL'e özel; eski SQL Server migration'ları bırakıldı):
  1. `InitialPostgres`
  2. `UseXminConcurrencyToken` — eski `bytea` RowVersion sütunlarını kaldırır.
  3. `StoreOnlyCardLast4` — `CardLast4 char(4)` ekler, mevcut kartların son 4 hanesini `RIGHT("CardNumber", 4)` ile kopyalar, sonra `CardNumber` sütununu siler. (`main`'deki SQL Server sürümünün PostgreSQL karşılığı.)
- `BaseEntity.RowVersion` (`uint`), Npgsql'de her güncellemede değişen `xmin` sütununa eşlenir; diğer sağlayıcılarda (testlerde SQLite) sıradan eşzamanlılık belirtecidir.
- İki işlem aynı cüzdan/emir satırını aynı anda güncellerse ikincisi `DbUpdateConcurrencyException` alır; `GenericRepository`/`UnitOfWork` bunu kullanıcı dostu mesaja çevirir.
- Çoklu instance'ta işçilerin çift çalışmasına karşı asıl koruma dağıtık kilittir; `xmin` ikinci güvenlik katmanıdır → [[Bekleyen emir işçisi]].
- Render'da yönetilen PostgreSQL kullanılır → [[Docker, CI-CD ve Render]].

## Yapılandırma
- `appsettings.json`: `Host=localhost;Port=5432;Database=tradeturk;Username=postgres` (şifresiz); yerel şifre `appsettings.Development.json`'da.
- `docker-compose.yml`: `postgres:16-alpine` servisi (sağlık kontrollü, host'a açık değil); şifre `POSTGRES_PASSWORD` ile zorunlu.

## Açık noktalar
- `docs/yapilan-gelistirmeler.md` tarihli bir rapor olarak hâlâ SQL Server'dan söz ediyor.
- Migration zinciri (özellikle `StoreOnlyCardLast4`) gerçek bir PostgreSQL'de henüz denenmedi; testler SQLite'ta koşuyor.

## Kaynak
`Data/ApplicationDbContext.cs`, `Data/Configurations/*`, `Migrations/*`, `Domain/Common/BaseEntity.cs`

## İlgili
- [[Mimari ve CQRS]]
- [[Demo cüzdan ve sanal kart]]

← [[TradeTurk Özellikler]]
