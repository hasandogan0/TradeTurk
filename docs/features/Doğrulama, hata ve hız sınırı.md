---
tags: [tradeturk, ozellik, guvenlik, api]
durum: tamamlandı
katman: Application / WebAPI
guncelleme: 2026-12-06
---
# Doğrulama, hata ve hız sınırı

API'nin girdiyi doğrulaması, hataları tek biçimde ve güvenli döndürmesi, kötüye kullanıma karşı istek sınırları ve güvenlik başlıkları.

## Doğrulama (FluentValidation + MediatR)
- `ValidationBehavior<,>` MediatR pipeline'ında çalışır; hata varsa `ValidationException` fırlatılır.
- Validator'lar: kayıt, giriş, alım, satım, **emir oluşturma**, **profil güncelleme**, **parola değişimi**, **canlı fiyat sorgusu**.
- Ortak kurallar `ValidationRules`'ta: desteklenen sembol beyaz listesi, ortak parola politikası.
- Miktar/fiyat alanlarında üst sınır ve alan uzunlukları veritabanı sınırlarıyla uyumlu.
- Binance'e giden sembol `Uri.EscapeDataString` ile encode edilir.

## Hata yönetimi (`ExceptionHandlingMiddleware`)
Yanıt biçimi: `{ statusCode, message, errors, timestamp }` (camelCase). İş kuralı hataları `DomainException` tipindedir.

| İstisna | Durum | İstemciye giden mesaj |
|---|---|---|
| `ValidationException` | 400 | "Lutfen formdaki bilgileri kontrol edin." + alan hataları |
| `DomainException` | 400 | istisnanın kendi mesajı |
| `UnauthorizedAccessException` | 401 | istisnanın mesajı |
| diğer her şey | 500 | **genel** mesaj; ayrıntı yalnızca loglanır |

İş kuralı redleri `Information`, beklenmeyen hatalar `Error` seviyesinde loglanır. Böylece iç ayrıntı istemciye sızmaz.

## Hız sınırı
- **Genel**: dakikada 120 istek (`RateLimiting:GlobalPermitPerMinute`); kimliği doğrulanmış isteklerde **kullanıcı**, diğerlerinde **IP** bazlı.
- **`auth` politikası**: `register`, `login`, `refresh` için IP başına dakikada **10** istek (`RateLimiting:AuthPermitPerMinute`).
- Aşılınca `429`.
- Reverse proxy arkasında doğru istemci IP'si için `UseForwardedHeaders` açık (`ReverseProxy:KnownProxies/KnownNetworks`).

## Güvenlik başlıkları ve CORS
- `SecurityHeadersMiddleware` API yanıtlarına güvenlik başlıkları ekler; production'da HSTS açıktır. Frontend için CSP vb. başlıklar `nginx.conf`'tadır → [[Docker, CI-CD ve Render]].
- CORS: yalnızca `Frontend:BaseUrl` ve `localhost:5173` / `127.0.0.1:5173`; kimlik bilgisi izinli (cookie için gerekli).
- Swagger yalnızca Development'ta; Bearer güvenlik şeması tanımlı. `/health` uç noktası var.

## Kaynak
`Application/Common/Behaviors/ValidationBehavior.cs`, `Common/Validation/ValidationRules.cs`, `WebAPI/Middleware/*`, `WebAPI/Program.cs`

## İlgili
- [[Mimari ve CQRS]]
- [[Kimlik doğrulama]]

← [[TradeTurk Özellikler]]
