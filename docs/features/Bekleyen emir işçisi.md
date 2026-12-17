---
tags: [tradeturk, ozellik, arka-plan, emir]
durum: tamamlandı
katman: Infrastructure
guncelleme: 2026-12-06
---
# Bekleyen emir işçisi

`PendingOrderWorker`, bekleyen limit / stop-loss / take-profit emirlerini düzenli aralıkla kontrol eder ve fiyat koşulu oluşunca gerçekleştirir.

## Ayrıntılar
- Her **30 saniyede** bir `ProcessPendingOrdersCommand` çalışır.
- **Tek instance**: işçi, `pending-orders` adlı bir **dağıtık kilit** (Redis `LockTake`/`LockRelease`) almadan çalışmaz. Birden fazla API örneği olsa da aynı anda yalnızca biri emirleri işler. Redis yoksa süreç içi kilide düşülür.
- Handler `Pending` emirleri oluşturulma sırasına göre tarar, her sembolün fiyatını alır ve `ShouldExecute` ile karşılaştırır.
- Koşul sağlanırsa bakiye/varlık yeniden doğrulanır:
  - yetersizse emir **`Failed`** olur,
  - yeterliyse cüzdan, varlık ve işlem kaydı güncellenir, emir **`Filled`** olur.
- Sonuç iki liste olarak döner (gerçekleşenler / başarısızlar); değişiklik varsa **her zaman** kaydedilir.
- Her gerçekleşme ve başarısızlık [[Denetim kaydı]]na yazılır.
- Her emrin sahibine ayrı bildirim gönderilir → [[Bildirimler]].
- Hata olursa işçi çökmez, uyarı loglar ve sonraki turda devam eder.

## Kaynak
`BackgroundJobs/PendingOrderWorker.cs`, `Services/DistributedLockService.cs`, `Features/Orders/Commands/ProcessPendingOrdersCommandHandler.cs`

## İlgili
- [[Gelişmiş emirler]]
- [[PostgreSQL ve eşzamanlılık]] (`xmin` ile ikinci güvenlik katmanı)

← [[TradeTurk Özellikler]]
