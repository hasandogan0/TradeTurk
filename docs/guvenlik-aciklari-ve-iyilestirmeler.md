# TRadeTurk – Güvenlik Açıkları ve Geliştirilmesi Gereken Alanlar

Bu belge, kaynak kodun statik incelemesiyle hazırlanmıştır (2 Aralık 2026). Bulgular önem derecesine göre sıralanmıştır. Dosya yolları repo köküne göredir.

> **Güncelleme (2 Aralık 2026):** Bulguların büyük kısmı düzeltildi. Her maddenin durumu aşağıdaki tabloda, yapılan değişikliklerin özeti ise belgenin sonundaki **"Düzeltme Durumu"** bölümündedir. Aşağıdaki ayrıntılı açıklamalar, düzeltme öncesi durumu kayıt amacıyla anlatır.

**Önem dereceleri:** 🔴 Kritik · 🟠 Yüksek · 🟡 Orta · 🔵 Düşük / iyileştirme

## Özet Tablo

| # | Bulgu | Derece | Durum |
|---|---|---|---|
| 1 | `/api/wallet/{userId}` ve `/api/assets/{userId}` ile başka kullanıcıların verisine erişim (IDOR) | 🔴 | ✅ Düzeltildi |
| 2 | SignalR `PriceHub.SendPriceUpdate` herkese açık – sahte fiyat yayını | 🔴 | ✅ Düzeltildi |
| 3 | Koda gömülü varsayılan JWT secret'ı | 🔴 | ✅ Düzeltildi |
| 4 | docker-compose'da Development ortamı, varsayılan şifreler, dışa açık Redis/SQL portları | 🟠 | ✅ Düzeltildi |
| 5 | Şifre değiştirme doğrulaması yok, oturumlar iptal edilmiyor | 🟠 | ✅ Düzeltildi |
| 6 | Giriş denemelerine karşı hesap kilitleme / brute-force koruması yok | 🟠 | ✅ Düzeltildi |
| 7 | Refresh token yeniden kullanım tespiti yok; logout token sahipliğini kontrol etmiyor | 🟠 | ✅ Düzeltildi |
| 8 | Bekleyen emirler bakiye rezerve etmiyor; başarısız emirler kaydedilmeyebiliyor | 🟠 | ✅ Düzeltildi |
| 9 | Kullanıcı girdisi Binance URL'ine encode edilmeden ekleniyor; trade uç noktasında sembol kontrolü yok | 🟡 | ✅ Düzeltildi |
| 10 | Kendi yazılmış JWT doğrulayıcı | 🟡 | ✅ Düzeltildi |
| 11 | Token'ların `sessionStorage`'da tutulması, CSP/güvenlik başlıklarının olmaması | 🟡 | ✅ Düzeltildi |
| 12 | Proxy arkasında rate limiting'in yanlış çalışması (ForwardedHeaders yok) | 🟡 | ✅ Düzeltildi |
| 13 | Eksik doğrulayıcılar (CreateOrder, UpdateCurrentUser, ChangePassword) | 🟡 | ✅ Düzeltildi |
| 14 | Kart numarasının düz metin saklanması | 🟡 | ✅ Düzeltildi |
| 15 | Emir bildirimlerinin tüm kullanıcılara yayınlanması | 🔵 | ✅ Düzeltildi |
| 16 | Audit log'un ana işlemle atomik olmaması | 🔵 | ✅ Düzeltildi |
| 17 | Çoklu instance'ta arka plan işçilerinin çift çalışması | 🔵 | ✅ Düzeltildi |
| 18 | Kod kalitesi, test ve DevOps iyileştirmeleri | 🔵 | 🟡 Büyük ölçüde |

---

## 🔴 Kritik

### 1. Yetkisiz veri erişimi (IDOR) – `/api/wallet/{userId}` ve `/api/assets/{userId}`
**Dosyalar:** `src/TRadeTurk.WebAPI/Controllers/WalletController.cs`, `src/TRadeTurk.WebAPI/Controllers/AssetsController.cs`

Her iki controller'da `{userId}` parametresi alan uç noktalar, token'daki kullanıcıyla eşleşip eşleşmediğini kontrol etmeden `_currentUserContext.SetUserId(userId)` çağırıyor ve o kullanıcının verisini döndürüyor. Giriş yapmış **herhangi bir kullanıcı**, başka bir kullanıcının GUID'ini bildiği anda cüzdan bakiyesini ve varlıklarını okuyabilir. GUID'ler de API yanıtlarında (`AssetDto.UserId`, `UserDto.Id` vb.) dolaşıyor.

**Öneri:** Bu uç noktaları tamamen kaldırın (frontend zaten yalnızca `/me` kullanıyor) ya da yalnızca admin rolüne açın. `ICurrentUserContext`'i dışarıdan atanabilir olmaktan çıkarıp doğrudan `HttpContext.User`'dan okuyan bir yapıya dönüştürün. Entegrasyon testlerine "başka kullanıcının kaynağına erişim 403/404 döner" senaryosu ekleyin.

### 2. SignalR hub'ında herkese açık `SendPriceUpdate`
**Dosya:** `src/TRadeTurk.Infrastructure/Hubs/PriceHub.cs`

`PriceHub` hiçbir yetkilendirme içermiyor ve `SendPriceUpdate(symbol, price)` metodu **istemciden çağrılabilir**. Kimliği doğrulanmamış bir saldırgan hub'a bağlanıp `ReceivePriceUpdate` olayıyla tüm kullanıcılara sahte fiyat yayınlayabilir; frontend (`frontend/src/App.tsx`) bu değeri doğrudan ekrandaki fiyat olarak gösteriyor. Bu, kullanıcıları yanlış fiyatla işlem yapmaya yönlendirebilir (piyasa manipülasyonu / phishing).

**Öneri:** Metodu hub'dan silin (yayın zaten `IHubContext<PriceHub>` ile sunucudan yapılıyor). Hub'a `[Authorize]` ekleyin veya en azından istemcinin çağırabileceği metot bırakmayın. Kullanıcıya özel bildirimler için `Clients.User(...)` kullanın.

### 3. Koda gömülü varsayılan JWT secret'ı
**Dosyalar:** `src/TRadeTurk.Infrastructure/Services/JwtTokenService.cs`, `src/TRadeTurk.WebAPI/Authentication/JwtAuthenticationHandler.cs`, `src/TRadeTurk.WebAPI/appsettings.json`, `docker-compose.yml`

`Jwt:Secret` tanımlı değilse kod, herkese açık repodaki sabit bir değere düşüyor; aynı değer `appsettings.json` ve `docker-compose.yml` içinde de var. Production'da bu değişken unutulursa **herkes herhangi bir kullanıcı adına geçerli token üretebilir**.

**Öneri:** Fallback'i kaldırın; secret yoksa veya 32 bayttan kısaysa uygulama başlangıçta hata versin. Secret'ı `appsettings.json`'dan çıkarıp User Secrets / ortam değişkeni / secret manager'dan okuyun. Mevcut secret'ı yayında kullanılmışsa değiştirin.

---

## 🟠 Yüksek

### 4. Docker Compose yapılandırması
**Dosyalar:** `docker-compose.yml`, `.env.example`

- API container'ı `ASPNETCORE_ENVIRONMENT: Development` ile çalışıyor → Swagger açık, HTTPS yönlendirmesi kapalı, detaylı hata davranışları.
- SQL Server `sa` kullanıcısıyla bağlanılıyor; varsayılan şifre repo'da açık (`.env.example` ve compose fallback).
- Redis **şifresiz** ve `6379`, SQL Server `1433` host'a açık yayınlanıyor.
- API imajı `10.0-preview` SDK/runtime kullanıyor ve root kullanıcıyla çalışıyor.

**Öneri:** Compose'u geliştirme ve production olarak ayırın; production'da `Production` ortamı, uygulamaya özel en az yetkili DB kullanıcısı, `requirepass`'lı Redis, iç ağ dışında port yayınlamama, kararlı .NET imajı ve `USER app` kullanın. Fallback şifreleri kaldırın.

### 5. Şifre değiştirme zayıflıkları
**Dosyalar:** `src/TRadeTurk.Application/Features/Users/Commands/ChangePasswordCommandHandler.cs`

- `ChangePasswordCommand` için doğrulayıcı yok: yeni şifre 1 karakter olabilir (kayıttaki 8 karakter kuralı atlanıyor).
- Şifre değişince mevcut refresh token'lar iptal edilmiyor; ele geçirilmiş bir oturum 14 gün daha geçerli kalır.

**Öneri:** `ChangePasswordCommandValidator` ekleyin (min. uzunluk, karmaşıklık, eskisiyle aynı olmama). Şifre değişiminde kullanıcının tüm aktif refresh token'larını iptal edin. Kayıttaki şifre politikasını da güçlendirin (yalnızca uzunluk kontrolü var).

### 6. Brute-force / hesap kilitleme yok
**Dosya:** `src/TRadeTurk.Application/Features/Auth/Commands/LoginCommandHandler.cs`

Tek koruma, IP başına dakikada 120 isteklik global sınır. Bu, tek bir hesaba saatte ~7.000 şifre denemesine izin verir; dağıtık IP'lerle sınırsızdır. Başarısız girişler audit log'a da yazılmıyor.

**Öneri:** Auth uç noktalarına ayrı ve sıkı bir rate-limit politikası (`[EnableRateLimiting("auth")]`), hesap bazlı başarısız deneme sayacı ve geçici kilitleme, başarısız denemelerin audit log'a yazılması. İsteğe bağlı CAPTCHA / 2FA.

### 7. Refresh token yönetimi
**Dosyalar:** `src/TRadeTurk.Application/Features/Auth/Commands/RefreshTokenCommandHandler.cs`, `LogoutCommandHandler.cs`

- Rotasyon var ancak **yeniden kullanım tespiti** yok: iptal edilmiş bir token tekrar kullanılırsa sadece hata dönülüyor; o token ailesine ait tüm oturumlar iptal edilmiyor (çalınmış token senaryosu).
- `Logout`, gelen refresh token'ın çağıran kullanıcıya ait olup olmadığını kontrol etmiyor.
- `/api/auth/refresh` hata durumunda `InvalidOperationException` → 400 dönüyor; 401 daha doğru olur.

**Öneri:** Token ailesi/zinciri tutun, iptal edilmiş token tekrar gelirse tüm aileyi iptal edin. Logout'ta `token.UserId == currentUserId` kontrolü ekleyin. Refresh token'ı `HttpOnly; Secure; SameSite=Strict` cookie'ye taşımayı değerlendirin.

### 8. Emir motoru tutarlılık sorunları
**Dosyalar:** `src/TRadeTurk.Application/Features/Orders/Commands/ProcessPendingOrdersCommandHandler.cs`, `CreateOrderCommandHandler.cs`, `OrderExecutionService.cs`

- Bekleyen LIMIT/STOP emirleri **bakiye veya varlık rezerve etmiyor**. Kullanıcı bakiyesinin çok üzerinde toplam tutarda emir açabilir; emirler tetiklendiğinde başarısız olur.
- `ProcessPendingOrdersCommandHandler` yalnızca `executed > 0` ise `SaveChangesAsync` çağırıyor. Bir döngüde hiçbir emir gerçekleşmez ama bazıları `Fail()` olursa bu durum **kaydedilmiyor**, emirler sonsuza kadar tekrar işleniyor.
- Döngü içinde `ExecuteAsync` istisna fırlatırsa (ör. `DeductFiat` yetersiz bakiye) tüm parti yarıda kalıyor, aynı istisna her 30 saniyede tekrar ediyor.
- Alım validasyonu emir fiyatıyla yapılıyor ancak gerçekleşme `currentPrice` ile; STOP_LOSS BUY'da fiyat tetik fiyatının üzerinde olabileceği için bakiye kontrolü yetersiz kalabilir.
- `/api/trade/buy|sell` uç noktaları `RequestedPrice`'ı yalnızca kayma raporlaması için kullanıyor; **maksimum kayma koruması** yok.

**Öneri:** Emir açılırken `ReservedBalance` / `LockedAmount` ile rezervasyon, iptal/başarısızlıkta serbest bırakma. Her emri kendi try/catch'i ve kaydıyla işleyin; değişiklik varsa her zaman kaydedin. Kayma toleransı parametresi ekleyin.

---

## 🟡 Orta

### 9. Binance çağrılarında girdi kontrolü
**Dosyalar:** `src/TRadeTurk.Infrastructure/Services/BinanceService.cs`, `src/TRadeTurk.WebAPI/Controllers/PricesController.cs`, `src/TRadeTurk.Application/Features/Assets/Commands/BuyAssetCommandHandler.cs`

- `/api/prices/{symbol}` anonim ve sembol, `ticker/price?symbol={symbol}` şeklinde **URL-encode edilmeden** Binance URL'ine ekleniyor (query parametre enjeksiyonu). Desteklenmeyen semboller her seferinde dış API çağrısı tetikleyip hata/500'e yol açabilir; bu da Binance kotasının tüketilmesine imkân verir.
- `BuyAsset/SellAsset` handler'ları `MarketSymbols.IsSupported` kontrolü yapmıyor (emir handler'ı yapıyor). Kullanıcı, desteklenen listede olmayan herhangi bir Binance paritesiyle işlem yapabilir.

**Öneri:** Tüm fiyat/işlem girişlerinde beyaz liste kontrolü (`MarketSymbols.IsSupported`) ve `Uri.EscapeDataString`. Validator'lara sembol format kuralı (`^[A-Z0-9]{5,20}$`).

### 10. Kendi yazılmış JWT altyapısı
**Dosyalar:** `JwtAuthenticationHandler.cs`, `JwtTokenService.cs`

İmza kontrolü doğru görünse de `alg` başlığı doğrulanmıyor, `nbf` kontrolü ve saat kayması toleransı yok, bozuk payload'da `JsonDocument.Parse` istisnası 500'e dönüşebilir. Kendi yazılmış kriptografik kod bakım ve denetim riski taşır.

**Öneri:** `Microsoft.AspNetCore.Authentication.JwtBearer` ve `TokenValidationParameters` kullanın; SignalR için `OnMessageReceived` ile `access_token` query desteği ekleyin.

### 11. Frontend güvenliği
**Dosyalar:** `frontend/src/api.ts`, `frontend/Dockerfile`

- Access ve refresh token `sessionStorage`'da; herhangi bir XSS, 14 günlük refresh token'ın çalınmasına yol açar.
- nginx imajı varsayılan yapılandırmayla çalışıyor: **Content-Security-Policy, X-Frame-Options, X-Content-Type-Options, Referrer-Policy** başlıkları yok; SPA yönlendirme fallback'i tanımlı değil.
- Refresh isteği paralel 401'lerde birden çok kez tetiklenebilir; rotasyon nedeniyle ikinci istek başarısız olup kullanıcıyı çıkış yaptırabilir.

**Öneri:** Refresh token'ı HttpOnly cookie'ye taşıyın, özel `nginx.conf` ile güvenlik başlıkları ve `try_files $uri /index.html` ekleyin, refresh işlemini tek bir paylaşılan promise ile kuyruklayın.

### 12. Proxy arkasında rate limiting ve IP kaydı
**Dosyalar:** `src/TRadeTurk.WebAPI/Program.cs`, `AuditLoggingService.cs`

`UseForwardedHeaders` yapılandırılmamış. Uygulama bir reverse proxy/load balancer arkasında çalıştığında tüm istekler aynı IP'den geliyor gibi görünür: rate limit tüm kullanıcıları birlikte kısıtlar, audit log'daki IP adresleri anlamsızlaşır.

**Öneri:** Güvenilir proxy listesiyle `ForwardedHeadersOptions` yapılandırın; kimliği doğrulanmış isteklerde rate-limit bölümünü kullanıcı kimliğine göre yapın. `AllowedHosts: "*"` değerini production'da daraltın.

### 13. Eksik doğrulayıcılar
`CreateOrderCommand`, `UpdateCurrentUserCommand`, `ChangePasswordCommand` için FluentValidation sınıfı yok. Örneğin `UpdateCurrentUser` ile e-posta formatı, kullanıcı adı uzunluğu, `PreferredCurrency` / `ThemePreference` için izin verilen değerler kontrol edilmiyor; alan uzunlukları DB sınırına kadar serbest. Miktar/fiyat alanlarında üst sınır ve ondalık hassasiyet kontrolü yok.

### 14. Kart numarasının düz metin saklanması
**Dosya:** `src/TRadeTurk.Domain/Entities/Card.cs`

Sanal kart numarası veritabanında açık metin. Demo olsa da gerçek kart verisine geçilirse PCI-DSS'e aykırı olur. **Öneri:** Yalnızca son 4 haneyi + token/şifreli değeri saklayın.

---

## 🔵 Düşük / İyileştirme

### 15. Bildirimlerin herkese yayınlanması
`PendingOrderWorker`, "X bekleyen emir gerçekleşti" bildirimini `Clients.All` ile **tüm** kullanıcılara gönderiyor. Kullanıcıya özel olmalı (`Clients.User(userId)`); hub kimlik doğrulaması bunun ön koşulu.

### 16. Audit log atomikliği
`AuditLoggingService.LogAsync` ana işlemden sonra ayrı bir `SaveChangesAsync` yapıyor; ana işlem başarılı olup log yazımı başarısız olursa iz kaybolur (ve istemciye hata dönebilir). Log kaydını aynı Unit of Work içinde kaydedin veya outbox deseni kullanın.

### 17. Çoklu instance'ta arka plan işçileri
Redis backplane ile yatay ölçekleme hedeflenmiş ancak `PendingOrderWorker` ve `PortfolioSnapshotWorker` her instance'ta çalışır: aynı emir iki kez işlenmeye çalışılır (RowVersion çakışması), snapshot'lar çoğalır. Dağıtık kilit (Redis lock) veya tek bir worker servisi kullanın.

### 18. Kod kalitesi, test ve DevOps
- **Boş test projeleri:** `tests/TRadeTurk.Domain.Tests`, `Application.Tests`, `Infrastructure.Tests`, `WebAPI.Tests` yalnızca boş `UnitTest1` içeriyor; silinmeli veya doldurulmalı.
- **Eksik test senaryoları:** IDOR, hub yetkisi, token yeniden kullanımı, şifre değişiminde oturum iptali, eşzamanlı alımlarda bakiye tutarlılığı, `ProcessPendingOrders` başarısızlık durumları.
- **Frontend:** `App.tsx` ~1070 satırlık tek dosya; bileşenlere ve hook'lara bölünmeli. Frontend testi (Vitest/Playwright) ve ESLint yok.
- **Sabitler:** Komisyon oranı (`0.001m`) üç ayrı yerde tekrarlanıyor; konfigürasyona taşınmalı.
- **Loglama:** `BinanceDataWorker` her ticker için Information seviyesinde log basıyor; `new Random()` yerine `Random.Shared` kullanılmalı. Fiyat yayını 2–4 dakikada bir — "canlı veri" için Binance WebSocket stream değerlendirilebilir.
- **Gözlemlenebilirlik:** Health check (`/health`), yapılandırılmış loglama (Serilog), metrikler/OpenTelemetry yok.
- **API:** Sürümleme yok; Swagger'da Bearer güvenlik şeması tanımlı değil; listeleme uç noktalarında sayfalama yok (`GetAllAsync`/`FindAsync` tüm kayıtları belleğe çekiyor).
- **CI/CD:** Bağımlılık ve güvenlik taraması (Dependabot, `dotnet list package --vulnerable`, `npm audit`, CodeQL) yok; CD yalnızca API imajını üretiyor, frontend imajı yayınlanmıyor; .NET preview sürümü kullanılıyor.
- **Ürün yol haritası (README):** E-posta doğrulama, şifre sıfırlama, cihaz/oturum yönetimi, kalıcı bildirim merkezi henüz yok.

---

## Önerilen Öncelik Sırası

1. IDOR uç noktalarını kaldır (#1) ve `PriceHub.SendPriceUpdate`'i sil + hub'ı yetkilendir (#2).
2. JWT secret fallback'ini kaldır, secret'ı yenile (#3); compose'u production için sertleştir (#4).
3. Şifre değiştirme doğrulaması + oturum iptali (#5), auth rate-limit ve kilitleme (#6), refresh token yeniden kullanım tespiti (#7).
4. Emir motorunda bakiye rezervasyonu ve hata yönetimi (#8), sembol beyaz listesi (#9).
5. Standart JwtBearer'a geçiş (#10), frontend güvenlik başlıkları ve cookie tabanlı refresh token (#11), forwarded headers (#12).
6. Kalan doğrulayıcılar, testler ve DevOps iyileştirmeleri.

---

## Düzeltme Durumu

### Yapılan düzeltmeler

| # | Değişiklik |
|---|---|
| 1 | `GET /api/wallet/{userId}` ve `GET /api/assets/{userId}` kaldırıldı; kullanıcı verisine yalnızca token'daki kimlikle (`/me`) erişiliyor. Entegrasyon testi: başka kullanıcının kaynağı 404 döner. |
| 2 | `PriceHub` artık istemcinin çağırabileceği hiçbir metot içermiyor. Hub bağlantısı `access_token` query parametresiyle kimliklendirilir; emir bildirimleri `Clients.User(userId)` ile yalnızca emrin sahibine gider. |
| 3 | Koddaki varsayılan secret kaldırıldı. `JwtSettings` secret yoksa veya 32 bayttan kısaysa uygulamanın başlamasını engeller. Geliştirme secret'ı yalnızca `appsettings.Development.json` içinde. |
| 4 | `docker-compose.yml`: varsayılan şifre yok (`${VAR:?}` zorunlu), ortam varsayılanı `Production`, Redis `requirepass` ile korunuyor, Redis ve SQL Server portları host'a açılmıyor. API imajı kararlı `10.0` sürümüyle ve root olmayan kullanıcıyla çalışıyor; `.dockerignore` eklendi. |
| 5 | Ortak şifre politikası (8–128 karakter, büyük/küçük harf, rakam) kayıt ve şifre değişikliğinde uygulanıyor; yeni şifre eskisiyle aynı olamaz. Şifre değişince tüm refresh token'lar iptal ediliyor. |
| 6 | Hesap başına başarısız giriş sayacı (`LoginAttemptService`, Redis/in-memory): 5 hatalı denemede 15 dk kilit (yapılandırılabilir). Başarısız ve kilitli girişler audit log'a yazılıyor. `register/login/refresh` için IP başına dakikada 10 isteklik ayrı rate-limit politikası var. |
| 7 | İptal edilmiş bir refresh token tekrar kullanılırsa kullanıcının tüm oturumları iptal ediliyor ve audit log'a `RefreshTokenReuseDetected` yazılıyor. Logout yalnızca çağıranın kendi token'ını iptal ediyor. Geçersiz refresh artık 401 dönüyor. |
| 8 | Bekleyen BUY emirleri USDT, SELL emirleri varlık rezerve ediyor (`OrderReservations`); yeni emirler ve anlık alım/satım yalnızca rezerve edilmemiş bakiyeyi kullanabiliyor. Başarısız emirler artık her zaman kaydediliyor. Anlık işlemlere isteğe bağlı `maxSlippagePercent` koruması eklendi (frontend varsayılanı %2). |
| 9 | Fiyat sorgusu, anlık alım/satım ve emir oluşturmada sembol beyaz listesi zorunlu; Binance URL parametreleri `Uri.EscapeDataString` ile encode ediliyor. |
| 10 | JWT doğrulayıcı: `alg=HS256` zorunlu, `nbf` ve 30 sn saat toleransı, bozuk token'da 500 yerine 401, tür kontrollü claim okuma. Token'a `nbf` ve `jti` eklendi. |
| 11 | Frontend `nginx.conf`: CSP, X-Frame-Options, X-Content-Type-Options, Referrer-Policy, Permissions-Policy, SPA fallback, root olmayan nginx imajı. Token yenileme tek istekte birleştiriliyor (paralel 401'lerde oturum düşmüyor). API yanıtlarına da güvenlik başlıkları ekleniyor (`SecurityHeadersMiddleware`), production'da HSTS açık. |
| 12 | `UseForwardedHeaders` (`ReverseProxy:KnownProxies/KnownNetworks` ile). Global rate limit kimliği doğrulanmış isteklerde kullanıcı, diğerlerinde IP bazlı. |
| 13 | `CreateOrderCommand`, `UpdateCurrentUserCommand`, `ChangePasswordCommand`, `GetLivePriceQuery` doğrulayıcıları eklendi; miktar/fiyat üst sınırları ve alan uzunlukları DB sınırlarıyla uyumlu. |
| 15 | Emir bildirimleri yalnızca ilgili kullanıcıya gidiyor ve emir bazında (gerçekleşti / başarısız) bilgi veriyor. |
| 18 | Boş test projeleri kaldırıldı; 14 yeni entegrasyon testi ve 8 yeni unit test eklendi (toplam 79 test). Komisyon oranı tek sabitte (`TradingConstants`). Redis erişilemezken 30 sn devre kesici (tekrarlayan zaman aşımları önlendi). `/health` uç noktası. NuGet paketleri 10.0.15'e, Swashbuckle 10.3.1'e yükseltildi; npm bağımlılık açıkları giderildi (`npm audit`: 0). CI'a NuGet açık taraması ve `npm audit`, Dependabot yapılandırması ve CD'ye frontend imajı eklendi. |

### İkinci tur düzeltmeler

| # | Değişiklik |
|---|---|
| 7, 11 | Refresh token artık yanıt gövdesinde dönmüyor; `HttpOnly`, `SameSite=Strict`, `Path=/api/auth` (Development dışında `Secure`) bir cookie ile taşınıyor. `refresh` ve `logout` uç noktaları CSRF'e karşı özel `X-TradeTurk-Csrf` başlığı istiyor. Frontend access token'ı yalnızca bellekte tutuyor (`sessionStorage` kullanılmıyor); sayfa yenilendiğinde oturum cookie ile geri yükleniyor. |
| 10 | Kendi yazılmış JWT kodu kaldırıldı. Token üretimi `Microsoft.IdentityModel.JsonWebTokens`, doğrulama `Microsoft.AspNetCore.Authentication.JwtBearer` ile yapılıyor (yalnızca HS256, issuer/audience/lifetime/imza zorunlu, 30 sn saat toleransı). SignalR token'ı yalnızca hub yolunda query string'den kabul ediliyor. |
| 14 | Veritabanında artık tam kart numarası tutulmuyor, yalnızca son 4 hane (`CardLast4`). `StoreOnlyCardLast4` migration'ı mevcut kayıtların son 4 hanesini kopyalayıp `CardNumber` sütununu siliyor. |
| 16 | `IAuditService.StageAsync` denetim kaydını mevcut Unit of Work'e ekliyor; kayıt ve denetlenen değişiklik aynı `SaveChanges` içinde birlikte yazılıyor ya da birlikte başarısız oluyor. Veri değişikliği olmayan olaylar (başarısız giriş, kilit) `LogAsync` ile hemen yazılıyor. Worker'ın gerçekleştirdiği/başarısız saydığı emirler de artık denetleniyor. |
| 17 | `RedisDistributedLockService` (Redis `LockTake`/`LockRelease`) ile bekleyen emir ve portföy snapshot işleri aynı anda tek bir instance'ta çalışıyor; snapshot kilidi aralık boyunca tutulduğu için instance sayısından bağımsız olarak aralık başına bir tur alınıyor. Redis yoksa süreç içi kilide düşülüyor. |
| Hata mesajları | İş kuralı hataları `DomainException` tipine taşındı. `ExceptionHandlingMiddleware` yalnızca `DomainException`, doğrulama ve yetki hatalarının mesajını istemciye gönderiyor; diğer tüm hatalar genel mesaj ve `traceId` ile dönüyor, iş kuralı redleri Error yerine Information seviyesinde loglanıyor. |
| Kilitleme DoS'u | Kilit iki eşikli: hesap+IP için 5 hatalı deneme, hesap genelinde (tüm IP'ler) 50 hatalı deneme. Farklı bir ağdan gelen saldırgan gerçek kullanıcıyı 5 denemeyle kilitleyemiyor; dağıtık saldırılar ise yine sınırlanıyor. |
| 18 | Swagger'da Bearer güvenlik şeması; işlem ve emir geçmişinde veritabanı tarafında sayfalama (`page`, `pageSize` ≤ 100); Development dışında JSON (yapılandırılmış) konsol logları; frontend için Vitest birim testleri ve CI adımı. Toplam test: 46 unit + 45 entegrasyon + 9 frontend. |

### Hâlâ açık olan / sonraki adımlar

Güvenlik bulgularının tamamı kapatıldı. Kalan maddeler ürün ve operasyon geliştirmeleridir:

- **E-posta doğrulama ve şifre sıfırlama:** Bir e-posta sağlayıcısı (SMTP/SendGrid vb.) seçilmesini gerektiriyor.
- **OpenTelemetry metrik/trace:** Hangi toplayıcının (Prometheus, OTLP, Application Insights) kullanılacağına karar verilmeli; JSON loglar hazır.
- **API sürümleme:** Mevcut istemcileri kırmamak için `/api/v1` geçişinin planlanması gerekiyor.
- **`App.tsx`'in bileşenlere bölünmesi ve uçtan uca (Playwright) testler:** Davranış değiştirmeyen büyük bir refactor; ayrı bir iş olarak ele alınmalı.
- **Kilitleme bypass'ı:** IP bazlı eşik, çok sayıda IP kullanan saldırgana hesap başına 50 deneme hakkı tanır; daha sıkı bir koruma için CAPTCHA veya 2FA eklenebilir.
