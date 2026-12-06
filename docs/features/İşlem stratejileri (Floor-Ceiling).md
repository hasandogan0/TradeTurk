---
tags: [tradeturk, ozellik, tasarim-deseni, domain]
durum: hazır, kullanılmıyor
katman: Domain
guncelleme: 2026-12-06
---
# İşlem stratejileri (Floor / Ceiling)

Domain katmanında fiyata dayalı tetikleme kararını soyutlayan küçük bir **Strategy** kümesi.

## Ayrıntılar
- `ITradingStrategy.ShouldExecute(currentPrice, averageCost?)` → bool.
- `FloorStrategy(floorPrice)` (taban / stop-loss): `currentPrice <= floorPrice`.
- `CeilingStrategy(ceilingPrice)` (tavan / take-profit): `currentPrice >= ceilingPrice`.
- `averageCost` parametresi ileride maliyete göre tetikleme (ör. yüzde kâr/zarar) için ayrılmış; şu an kullanılmıyor.

## Durum
Sınıflar tanımlı ama **hiçbir yerden çağrılmıyor** ve test edilmiyor. Gerçek tetikleme mantığı `OrderExecutionService.ShouldExecute` içinde ayrı bir `switch` ile yazılmış → [[Gelişmiş emirler]].

## Öneri
İki yoldan biri seçilmeli: emir tiplerini bu stratejilere bağlayarak tekrarı kaldırmak ya da kullanılmayan sınıfları silmek.

## Kaynak
`Domain/Strategies/*`

## İlgili
- [[Mimari ve CQRS]]
- [[Bekleyen emir işçisi]]

← [[TradeTurk Özellikler]]
