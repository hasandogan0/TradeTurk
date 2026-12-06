---
tags: [tradeturk, ozellik, guvenlik]
durum: tamamlandı
katman: Infrastructure
guncelleme: 2026-12-06
---
# Denetim kaydı

Önemli kullanıcı eylemlerinin kim, ne zaman, hangi IP ve tarayıcıyla yaptığının `AuditLogs` tablosuna yazılması.

## Ayrıntılar
- IP ve `User-Agent` `HttpContext`'ten alınır (yoksa `unknown`).
- **İki yazma yolu**:
  - `StageAsync(userId, action)`: kaydı mevcut Unit of Work'e ekler; veri değişikliğiyle **aynı `SaveChanges`** içinde yazılır, ya ikisi birden olur ya hiçbiri. Alım, satım, emir, parola değişimi, giriş başarısı gibi veri değiştiren eylemler bunu kullanır.
  - `LogAsync(userId, action)`: hemen kendi `SaveChanges`'ini yapar. Veri değişikliği olmayan olaylar için (başarısız giriş, kilit).
- Kaydedilen eylemler: `Register`, `Login`, `LoginFailed`, `LoginLockedOut`, `Logout`, `RefreshTokenReuseDetected`, `Buy <SEMBOL>`, `Sell <SEMBOL>`, `OrderCreate <SEMBOL> <YÖN> <TİP>`, `OrderCancel <SEMBOL>`, `PasswordChange`; ayrıca işçinin gerçekleştirdiği ya da başarısız saydığı emirler.
- `AuditLog` yapıcısı boş eylemi reddeder, alanları kırpar. `UserId` boş olabilir.

## Dikkat
- Profil güncelleme denetlenmiyor.
- Kayıtları okumak için uç ya da ekran yok; yalnızca testlerde doğrulanıyor.

## Kaynak
`Services/AuditLoggingService.cs`, `Domain/Entities/AuditLog.cs`, `Application/Common/Interfaces/IAuditService.cs`

## İlgili
- [[Kimlik doğrulama]]
- [[Test altyapısı]]

← [[TradeTurk Özellikler]]
