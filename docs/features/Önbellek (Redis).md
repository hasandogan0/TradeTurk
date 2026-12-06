---
tags: [tradeturk, ozellik, altyapi, onbellek]
durum: tamamlandı
katman: Infrastructure
guncelleme: 2026-12-06
---
# Önbellek (Redis)

Fiyat ve ticker verileri için dağıtık önbellek. Redis erişilemezse uygulama durmaz, bellek içi önbelleğe düşer.

## Ayrıntılar
- `ICacheService` arayüzü: `GetAsync`, `SetAsync` (süreli), `RemoveAsync`.
- `RedisCacheService` → `IDistributedCache` (StackExchange.Redis), anahtar öneki `tradeturk:`, değerler JSON.
- **Yedek**: Redis hata verirse uyarı loglanır ve `InMemoryCacheService` kullanılır (aynı anahtar).
- **Devre kesici**: Redis erişilemezse 30 sn boyunca Redis'e hiç gidilmez (doğrudan yedeğe düşülür); tekrarlayan zaman aşımları isteği yavaşlatmaz.
- Önbellek ayrıca giriş denemesi sayaçları ([[Kimlik doğrulama]]) ve dağıtık kilit için de kullanılır.
- Docker Compose Redis 7 içerir (şifreli); Render'da Redis uyumlu "Key Value" servisi kullanılır → [[Docker, CI-CD ve Render]].
- Aynı Redis, [[Canlı fiyat akışı]] için SignalR backplane olarak da kullanılır.

## Dikkat
- Yedek bellek önbelleği süreç başınadır; Redis kesilirse API örnekleri birbirinden farklı fiyat görebilir. Fiyat verisi için kabul edilebilir.

## Kaynak
`Services/RedisCacheService.cs`, `Services/InMemoryCacheService.cs`, `Application/Common/Interfaces/ICacheService.cs`

## İlgili
- [[Binance proxy ve fiyat sağlayıcı]]

← [[TradeTurk Özellikler]]
