---
tags: [tradeturk, ozellik, guvenlik]
durum: tamamlandı
katman: Infrastructure
guncelleme: 2026-12-06
---
# Denetim kaydı

Önemli kullanıcı eylemlerinin kim, ne zaman, hangi IP ve tarayıcıyla yaptığının `AuditLogs` tablosuna yazılması.

## Ayrıntılar
- `IAuditService.LogAsync(userId, action)` — IP ve `User-Agent` bilgisi `HttpContext`'ten alınır (yoksa `unknown`).
- Kaydedilen eylemler: `Register`, `Login`, `Logout`, `Buy <SEMBOL>`, `Sell <SEMBOL>`, `OrderCreate <SEMBOL> <YÖN> <TİP>`, `OrderCancel <SEMBOL>`, `PasswordChange`.
- `AuditLog` yapıcısı boş eylemi reddeder, alanları kırpar. `UserId` boş olabilir.
- Her çağrı kendi `SaveChanges` işlemini yapar; yani ana işlem kaydedildikten **sonra** ayrıca yazılır.

## Dikkat
- Denetim kaydı ayrı işlemde yazıldığı için ana işlem başarılı olup log yazılamazsa kayıt eksik kalabilir.
- Profil güncelleme ve token yenileme denetlenmiyor.
- Kayıtları okumak için uç ya da ekran yok; yalnızca testlerde doğrulanıyor.

## Kaynak
`Services/AuditLoggingService.cs`, `Domain/Entities/AuditLog.cs`, `Application/Common/Interfaces/IAuditService.cs`

## İlgili
- [[Kimlik doğrulama]]
- [[Test altyapısı]] (`AuditLogTests`)

← [[TradeTurk Özellikler]]
