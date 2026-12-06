---
tags: [tradeturk, ozellik, islem]
durum: tamamlandı
katman: Application
guncelleme: 2026-12-06
---
# Hızlı alım-satım

Anlık piyasa fiyatından al/sat. Kayma (slippage) ve komisyon simüle edilir.

## Uçlar
- `POST /api/trade/buy` ve `POST /api/trade/sell` — gövde: `symbol`, `amount`, `requestedPrice`.
- Başarılıysa `200`, başarısızsa `400` ve açıklayıcı mesaj döner.

## Alım akışı (`BuyAssetCommandHandler`)
1. Kullanıcının cüzdanı bulunur; güncel fiyat [[Binance proxy ve fiyat sağlayıcı]] üzerinden alınır.
2. **Kayma**: %0,05 – %0,20 arası rastgele oranda fiyat **artırılır** (`executedPrice = fiyat × (1 + kayma)`).
3. **Komisyon**: işlem tutarının **%0,1**'i. Cüzdandan `tutar + komisyon` düşülür.
4. Varlık yoksa oluşturulur, varsa miktar eklenip ortalama maliyet güncellenir → [[Varlıklar ve ortalama maliyet]].
5. `Transaction` (Buy, Completed) yazılır; kayma farkı `requestedPrice` ile gerçekleşen fiyat arasındaki fark olarak saklanır.

## Satım akışı (`SellAssetCommandHandler`)
- Yeterli varlık yoksa `Yetersiz kripto varlik.`
- Kayma fiyatı **düşürür**; komisyon gelirden kesilir, net tutar cüzdana eklenir.

## Ayrıntılar
- Doğrulama: sembol boş olamaz, miktar ve fiyat 0'dan büyük olmalı (FluentValidation) → [[Doğrulama, hata ve hız sınırı]].
- Kullanıcı kimliği istekten değil JWT'den alınır.
- İşlem sonrası [[Denetim kaydı]]na `Buy BTCUSDT` / `Sell BTCUSDT` yazılır.
- Frontend artık MARKET emirlerini bu uç yerine `POST /api/orders` ile gönderiyor; bu uçlar geriye dönük uyumluluk ve testler için duruyor → [[Gelişmiş emirler]].

## Dikkat
- Kayma `Random.Shared` ile üretildiği için sonuç her çağrıda değişir; testler bu nedenle kesin fiyat yerine aralık/bakiye değişimini doğrular.
- Gelişmiş emir akışındaki piyasa emri kayma uygulamaz, iki yol arasında küçük bir fark vardır.

## Kaynak
`Features/Assets/Commands/*`, `Features/Assets/Validators/*`, `Controllers/TradeController.cs`

## İlgili
- [[İşlem geçmişi]]
- [[Demo cüzdan ve sanal kart]]

← [[TradeTurk Özellikler]]
