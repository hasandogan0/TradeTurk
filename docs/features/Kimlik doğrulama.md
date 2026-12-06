---
tags: [tradeturk, ozellik, guvenlik]
durum: tamamlandı
katman: Application / Infrastructure / WebAPI
guncelleme: 2026-12-06
---
# Kimlik doğrulama

Kayıt, giriş, access token yenileme ve çıkış. Access token kısa ömürlü JWT; refresh token veritabanında hash'li saklanır ve tarayıcıya **HttpOnly cookie** olarak verilir.

## Ayrıntılar
- **Kayıt** (`POST /api/auth/register`): e-posta ve kullanıcı adı benzersiz. Kullanıcı, cüzdan ve sanal kart tek işlemde oluşur → [[Demo cüzdan ve sanal kart]].
- **Giriş** (`POST /api/auth/login`): e-posta **veya** kullanıcı adı. Hatalı bilgide hangisinin yanlış olduğu söylenmez.
- **Parola politikası**: 8–128 karakter, büyük harf, küçük harf ve rakam; kayıt ve parola değişiminde aynı kural → [[Doğrulama, hata ve hız sınırı]].
- **Access token**: HS256 JWT, varsayılan **15 dk** (`Jwt:AccessTokenMinutes`). Üretim `Microsoft.IdentityModel.JsonWebTokens`, doğrulama `JwtBearer` ile; yalnızca HS256, issuer/audience/süre/imza zorunlu, 30 sn saat toleransı. Token'da `nbf` ve `jti` var.
- **Gizli anahtar**: `Jwt:Secret` zorunlu ve en az 32 bayt; yoksa uygulama **başlamaz**. Koda gömülü yedek anahtar yok (geliştirme anahtarı yalnızca `appsettings.Development.json`'da).
- **Refresh token**: 64 baytlık rastgele değer, veritabanında **SHA-256 hash**, **14 gün**. Yanıt gövdesinde değil, `HttpOnly` + `SameSite=Strict` + `Path=/api/auth` cookie'sinde taşınır (Development dışında `Secure`).
- **CSRF koruması**: `refresh` ve `logout`, özel `X-TradeTurk-Csrf` başlığı ister.
- **Rotation** (`POST /api/auth/refresh`): eski token iptal, yenisi üretilir. Geçersiz token **401** döner.
- **Yeniden kullanım tespiti**: iptal edilmiş bir token tekrar gelirse kullanıcının **tüm oturumları** iptal edilir ve `RefreshTokenReuseDetected` denetim kaydı yazılır.
- **Çıkış** (`POST /api/auth/logout`): yalnızca çağıranın kendi token'ı iptal edilir.
- **Hesap kilitleme** (`LoginAttemptService`, Redis / bellek içi): hesap + IP başına **5** hatalı denemede, hesap genelinde (tüm IP'ler) **50** hatalı denemede **15 dk** kilit. Eşikler `Security:*` ile ayarlanır. Böylece başka ağdan biri gerçek kullanıcıyı 5 denemeyle kilitleyemez.
- Giriş uçlarına ayrı rate-limit uygulanır (IP başına 10/dk) → [[Doğrulama, hata ve hız sınırı]].
- **Frontend**: access token yalnızca **bellekte** tutulur (`sessionStorage` yok); sayfa yenilenince oturum cookie ile geri yüklenir → [[Web arayüzü]].
- Kayıt, giriş (başarılı/başarısız/kilitli), çıkış ve token yeniden kullanımı [[Denetim kaydı]]na yazılır.

## Kalan sınırlar
- E-posta doğrulama ve parola sıfırlama yok.
- IP bazlı eşik, çok sayıda IP kullanan saldırgana hesap başına 50 deneme hakkı tanır; CAPTCHA/2FA yok.

## Kaynak
`Features/Auth/*`, `Services/JwtSettings.cs`, `Services/JwtTokenService.cs`, `Services/RefreshTokenService.cs`, `Services/LoginAttemptService.cs`, `Controllers/AuthController.cs`, `WebAPI/Program.cs`

## İlgili
- [[Profil ve ayarlar]]
- [[Test altyapısı]]

← [[TradeTurk Özellikler]]
