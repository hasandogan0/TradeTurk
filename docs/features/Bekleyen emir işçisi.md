---
tags: [tradeturk, ozellik, arka-plan, emir]
durum: tamamlandı
katman: Infrastructure
guncelleme: 2026-12-06
---
# Bekleyen emir işçisi

`PendingOrderWorker`, bekleyen limit / stop-loss / take-profit emirlerini düzenli aralıkla kontrol eder ve fiyat koşulu oluşunca gerçekleştirir.

## Ayrıntılar
- Her **30 saniyede** bir `ProcessPendingOrdersCommand` çalıştırılır.
- Handler `Pending` emirleri oluşturulma sırasına göre tarar, her sembolün güncel fiyatını alır ve `ShouldExecute` ile karşılaştırır.
- Koşul sağlanırsa önce `ValidateAsync` ile bakiye/varlık yeniden doğrulanır:
  - yetersizse emir **`Failed`** olur,
  - yeterliyse cüzdan, varlık ve işlem kaydı güncellenir, emir **`Filled`** olur.
- Dönüş değeri gerçekleşen emir sayısıdır; en az biri gerçekleştiyse tek `SaveChanges` yapılır.
- Hata olursa işçi çökmez, uyarı loglar ve bir sonraki turda devam eder.
- Gerçekleşme olduğunda SignalR `ReceiveNotification` olayı yayınlanır → [[Bildirimler]].

## Dikkat
- Aynı veritabanına bağlı birden fazla API örneği çalışırsa her biri işçiyi çalıştırır. Aynı emrin çift gerçekleşmesini [[PostgreSQL ve eşzamanlılık]] içindeki `xmin` kontrolü engeller (ikinci kayıt eşzamanlılık hatası alır).

## Kaynak
`BackgroundJobs/PendingOrderWorker.cs`, `Features/Orders/Commands/ProcessPendingOrdersCommandHandler.cs`

## İlgili
- [[Gelişmiş emirler]]

← [[TradeTurk Özellikler]]
