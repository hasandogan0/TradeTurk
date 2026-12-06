---
tags: [tradeturk, ozellik, veritabani]
durum: devam ediyor
katman: Infrastructure
guncelleme: 2026-12-06
---
# PostgreSQL ve eşzamanlılık

Veritabanı SQL Server'dan **PostgreSQL**'e taşındı; iyimser eşzamanlılık (optimistic concurrency) için `xmin` sistem sütunu kullanılıyor.

## Ayrıntılar
- `UseNpgsql(DefaultConnection)`; uygulama açılışında migration otomatik uygulanır (Sqlite sağlayıcısı hariç — testlerde atlanır).
- Tablolar: Users, Wallets, Cards, Assets, Transactions, Orders, PortfolioSnapshots, RefreshTokens, AuditLogs.
- Migration'lar: `InitialPostgres` (işlenmiş) ve **`UseXminConcurrencyToken`** (henüz commit'lenmemiş).
- `BaseEntity.RowVersion` (`uint`) artık PostgreSQL'in her güncellemede değiştirdiği `xmin` sütununa eşlenir. Eski `bytea` RowVersion sütunları 9 tablodan **kaldırılır** (`Down` bunları geri ekler).
- Böylece aynı cüzdan/emir satırını iki işlem aynı anda güncellerse ikincisi `DbUpdateConcurrencyException` alır; bakiye ve emir çift işlenmesi engellenir → [[Bekleyen emir işçisi]].
- Render'da yönetilen PostgreSQL kullanılır → [[Docker, CI-CD ve Render]].

## Tutarsızlıklar (temizlenmeli)
- `appsettings.json` içindeki `DefaultConnection` hâlâ SQL Server LocalDB biçiminde.
- `docker-compose.yml` hâlâ `sqlserver` servisi ve SQL Server bağlantı dizesi içeriyor.
- `docs/kullanim-kilavuzu.md` yerel kurulumda SQL Server LocalDB'yi anlatıyor.

## Kaynak
`Data/ApplicationDbContext.cs`, `Data/Configurations/*`, `Migrations/*`, `Domain/Common/BaseEntity.cs`

## İlgili
- [[Mimari ve CQRS]]

← [[TradeTurk Özellikler]]
