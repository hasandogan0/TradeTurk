---
tags: [tradeturk, ozellik, guvenlik]
durum: tamamlandı
katman: Application / Infrastructure / WebAPI
guncelleme: 2026-12-06
---
# Kimlik doğrulama

Kayıt, giriş, access token yenileme ve çıkış. Access token kısa ömürlü JWT, refresh token ise veritabanında hash'li saklanan uzun ömürlü rastgele değerdir.

## Ayrıntılar
- **Kayıt** (`POST /api/auth/register`): e-posta ve kullanıcı adı benzersiz olmalı. Başarılı kayıt kullanıcı, cüzdan ve sanal kartı tek işlemde oluşturur → [[Demo cüzdan ve sanal kart]].
- **Giriş** (`POST /api/auth/login`): e-posta **veya** kullanıcı adı ile. Hatalı bilgide hangisinin yanlış olduğu söylenmez.
- **Access token**: HS256 imzalı JWT, **15 dakika** geçerli. `iss`, `aud`, `exp`, `sub` ve imza `JwtAuthenticationHandler` içinde elle doğrulanır; imza karşılaştırması sabit zamanlıdır.
- **Refresh token**: 64 baytlık rastgele değer (base64), veritabanında **SHA-256 hash'i** saklanır, **14 gün** geçerli.
- **Rotation** (`POST /api/auth/refresh`): eski refresh token iptal edilir, yenisi üretilir.
- **Çıkış** (`POST /api/auth/logout`): gönderilen refresh token iptal edilir (`RevokedAt`).
- **Parola**: ASP.NET Core `PasswordHasher` ile hash'lenir.
- **Doğrulama kuralları**: ad soyad ≥ 2, geçerli e-posta, kullanıcı adı ≥ 3, parola ≥ 8 karakter → [[Doğrulama, hata ve hız sınırı]].
- **Frontend**: tokenlar `sessionStorage`'da tutulur; axios interceptor 401 alınca refresh dener, olmazsa oturumu temizler → [[Web arayüzü]].
- Kayıt, giriş ve çıkış [[Denetim kaydı]]na yazılır.

## Dikkat
- JWT'yi kütüphane yerine `JwtTokenService` elle üretiyor. `Jwt:Secret` yapılandırılmazsa koddaki geliştirme anahtarına düşer; üretimde mutlaka ortam değişkeni verilmeli (Render'da `generateValue`).
- Refresh sırasında denetim kaydı yazılmaz; iptal edilmiş token'ın yeniden kullanımı ayrıca bir hırsızlık sinyali sayılmaz.

## Kaynak
`Features/Auth/*`, `Services/JwtTokenService.cs`, `Services/RefreshTokenService.cs`, `Services/PasswordHasher.cs`, `WebAPI/Authentication/JwtAuthenticationHandler.cs`, `Controllers/AuthController.cs`

## İlgili
- [[Profil ve ayarlar]]
- [[Test altyapısı]] (`RefreshToken_ShouldReturnNewAccessToken`, `Logout_ShouldRevokeRefreshToken`)

← [[TradeTurk Özellikler]]
