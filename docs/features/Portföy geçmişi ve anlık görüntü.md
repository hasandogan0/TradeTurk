---
tags: [tradeturk, ozellik, portfoy, arka-plan]
durum: tamamlandı
katman: Application / Infrastructure
guncelleme: 2026-12-06
---
# Portföy geçmişi ve anlık görüntü

Portföy değerinin zaman içindeki seyri (equity curve). `PortfolioSnapshotWorker` düzenli aralıkla her kullanıcı için bir anlık görüntü (snapshot) kaydeder.

## Anlık görüntü
- İşçi uygulama açılışında ve sonrasında **5 dakikada bir** çalışır.
- **Dağıtık kilit** (`portfolio-snapshots`) aralık boyunca tutulur; kaç API örneği olursa olsun aralık başına yalnızca **bir** tur snapshot alınır.
- `CreatePortfolioSnapshotsCommand` tüm kullanıcıları gezer; cüzdanı olmayanı atlar.
- Her kullanıcı için `PortfolioSnapshot`: `TotalValue`, `AvailableUSDT`, `AssetValue`, `TotalPnL`.

## Geçmiş sorgusu
- `GET /api/portfolio/history/me?range=7D`
- Aralıklar: `1D`, `7D`, `1M` (30 gün), `3M` (90 gün), `1Y` (365 gün). Geçersiz değer 7 güne düşer.
- Sonuç yalnızca oturumdaki kullanıcının kayıtlarıdır, zamana göre artan sıralıdır.
- Frontend `PortfolioHistoryChart` bileşeni aralık seçicisiyle çizer.

## Dikkat
- Kullanıcı sayısı arttıkça tek turda tüm kullanıcıları ve her varlığın fiyatını sorgulamak ölçeklenmez; sayfalama/toplu fiyat çekimi düşünülmeli.
- Snapshot tablosu sınırsız büyür; eski kayıtlar için saklama süresi (retention) tanımlı değil.

## Kaynak
`BackgroundJobs/PortfolioSnapshotWorker.cs`, `Features/Portfolio/Commands/*`, `Features/Portfolio/Queries/GetPortfolioHistoryQueryHandler.cs`, `Domain/Entities/PortfolioSnapshot.cs`

## İlgili
- [[Portföy özeti]]
- [[Web arayüzü]]

← [[TradeTurk Özellikler]]
