---
tags: [tradeturk, ozellik, cuzdan]
durum: tamamlandı
katman: Domain / Application
guncelleme: 2026-12-06
---
# Demo cüzdan ve sanal kart

Her yeni kullanıcıya otomatik olarak **50.000 USDT** demo bakiyeli bir cüzdan ve maskeli bir sanal kart verilir. Gerçek para yoktur; uygulama bir simülasyondur.

## Ayrıntılar
- `RegisterCommandHandler` sabit `DemoBalance = 50000m` ile `Wallet` ve `Card` oluşturur.
- `Wallet.FiatBalance` USDT bakiyesidir. `AddFiat` / `DeductFiat` negatif ya da sıfır tutarı reddeder; bakiye yetmezse `Yetersiz bakiye.` hatası verilir.
- **Sanal kart** (`VirtualCardFactory`): 16 haneli rastgele numara, 3 haneli CVV, rastgele son kullanma ayı ve 3–6 yıl sonrası bir yıl. Üretimde `RandomNumberGenerator` kullanılır.
- CVV **hash'lenerek** saklanır; ekranda kart numarası `**** **** **** 1234` biçiminde maskelenir.
- `GET /api/wallet/me` bakiye, varlıklar, portföy toplam değeri ve maskeli kartı döndürür. Fiyatı alınamayan varlık ortalama maliyetle değerlenir.
- `Card.DeductBalance` var ama alım-satım akışında kullanılmıyor; kart şimdilik görsel/ileriye dönük bir öğe.

## Dikkat
- `GET /api/wallet/{userId}` ve `GET /api/assets/{userId}` uçları `[Authorize]` ister ama gelen `userId`'nin oturumdaki kullanıcıya ait olup olmadığını **doğrulamaz**. Frontend ve testler `/me` uçlarını kullanıyor; bu iki uç ya kaldırılmalı ya da sahiplik kontrolü almalı.

## Kaynak
`Domain/Entities/Wallet.cs`, `Domain/Entities/Card.cs`, `Services/VirtualCardFactory.cs`, `Features/Wallets/Queries/*`, `Controllers/WalletController.cs`

## İlgili
- [[Kimlik doğrulama]]
- [[Varlıklar ve ortalama maliyet]]
- [[Hızlı alım-satım]]

← [[TradeTurk Özellikler]]
