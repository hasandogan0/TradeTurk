---
tags: [tradeturk, ozellik, guvenlik, api]
durum: tamamlandı
katman: Application / WebAPI
guncelleme: 2026-12-06
---
# Doğrulama, hata ve hız sınırı

API'nin girdiyi doğrulaması, hataları tek biçimde döndürmesi ve kötüye kullanıma karşı istek sınırı.

## Doğrulama (FluentValidation + MediatR)
- `ValidationBehavior<,>` MediatR pipeline'ında çalışır; tüm `AbstractValidator` sınıfları çalıştırılır, hata varsa `ValidationException` fırlatılır.
- Validator'lar: kayıt, giriş, alım, satım (bkz. [[Kimlik doğrulama]], [[Hızlı alım-satım]]).

## Hata yönetimi (`ExceptionHandlingMiddleware`)
Yanıt biçimi: `{ statusCode, message, errors, timestamp }` (camelCase).

| İstisna | Durum | Mesaj |
|---|---|---|
| `ValidationException` | 400 | "Lutfen formdaki bilgileri kontrol edin." + alan hataları |
| `InvalidOperationException` | 400 | istisnanın kendi mesajı |
| `ArgumentException` | 400 | istisnanın kendi mesajı |
| `UnauthorizedAccessException` | 401 | "Bu islem icin yetkiniz yok." |
| diğer | 500 | genel mesaj (ayrıntı loglanır) |

Frontend bu `message` alanını okuyup toast'ta gösterir.

## Hız sınırı
- IP başına **dakikada 120 istek** (sabit pencere, kuyruk yok); aşılınca `429`.

## CORS
- İzinli kaynak `Frontend:BaseUrl` ve `localhost:5173` / `127.0.0.1:5173`; kimlik bilgisi izinli.

## Dikkat
- Bazı işlem hataları (`InvalidOperationException`) iş kuralı mesajını olduğu gibi istemciye döndürür; bu bilinçli bir tercih ama iç ayrıntı sızdırmamaya dikkat edilmeli.
- Rate limiter Render gibi proxy arkasında tüm istekleri aynı IP gösterebilir (forwarded header yapılandırması yok).

## Kaynak
`Application/Common/Behaviors/ValidationBehavior.cs`, `WebAPI/Middleware/ExceptionHandlingMiddleware.cs`, `WebAPI/Program.cs`

## İlgili
- [[Mimari ve CQRS]]

← [[TradeTurk Özellikler]]
