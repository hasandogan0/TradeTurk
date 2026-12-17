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
- `Wallet.FiatBalance` USDT bakiyesidir. `AddFiat` / `DeductFiat` sıfır ya da negatif tutarı reddeder; bakiye yetmezse `Yetersiz bakiye.` hatası verilir.
- **Sanal kart** (`VirtualCardFactory`): 16 haneli rastgele numara, 3 haneli CVV, rastgele son kullanma tarihi; üretimde `RandomNumberGenerator` kullanılır.
- **Kart numarası saklanmaz**: veritabanında yalnızca **son 4 hane** (`CardLast4`) ve CVV hash'i durur (PCI-DSS: PAN at rest yok). Ekranda `**** **** **** 1234` olarak gösterilir.
- `GET /api/wallet/me` bakiye, varlıklar, portföy toplam değeri ve maskeli kartı döndürür. Fiyatı alınamayan varlık ortalama maliyetle değerlenir.
- Kullanıcı verisine yalnızca token'daki kimlikle erişilir. Eski `GET /api/wallet/{userId}` ve `/api/assets/{userId}` uçları (başkasının verisini okutan IDOR açığı) **kaldırıldı**; testte başka kullanıcının kaynağı 404 döner.
- `Card.DeductBalance` var ama alım-satım akışında kullanılmıyor; kart şimdilik görsel öğe.

## Kaynak
`Domain/Entities/Wallet.cs`, `Domain/Entities/Card.cs`, `Services/VirtualCardFactory.cs`, `Features/Wallets/Queries/*`, `Controllers/WalletController.cs`

## İlgili
- [[Kimlik doğrulama]]
- [[Varlıklar ve ortalama maliyet]]
- [[Hızlı alım-satım]]
- [[PostgreSQL ve eşzamanlılık]] (`StoreOnlyCardLast4` migration'ı)

← [[TradeTurk Özellikler]]
