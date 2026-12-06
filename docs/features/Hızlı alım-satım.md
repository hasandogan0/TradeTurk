---
tags: [tradeturk, ozellik, islem]
durum: tamamlandı
katman: Application
guncelleme: 2026-12-06
---
# Hızlı alım-satım

Anlık piyasa fiyatından al/sat. Kayma (slippage) ve komisyon simüle edilir.

## Uçlar
- `POST /api/trade/buy` ve `POST /api/trade/sell` — gövde: `symbol`, `amount`, `requestedPrice`, isteğe bağlı `maxSlippagePercent`.
- Başarılıysa `200`, başarısızsa `400` ve açıklayıcı mesaj döner.

## Alım akışı (`BuyAssetCommandHandler`)
1. Cüzdan bulunur; güncel fiyat [[Binance proxy ve fiyat sağlayıcı]] üzerinden alınır.
2. **Kayma**: %0,05 – %0,20 arası rastgele oranda fiyat **artırılır**.
3. **Kayma koruması**: `maxSlippagePercent` verilmişse, gerçekleşen fiyat istenen fiyattan bu orandan fazla sapıyorsa işlem reddedilir. Frontend varsayılanı **%2**, izin verilen aralık 0–10.
4. **Komisyon**: tutarın **%0,1**'i (`TradingConstants.CommissionRate`, tek sabit). Cüzdandan `tutar + komisyon` düşülür.
5. Yalnızca **rezerve edilmemiş** bakiye kullanılabilir (bekleyen alım emirleri bakiyeyi ayırır) → [[Gelişmiş emirler]].
6. Varlık oluşturulur/artırılır → [[Varlıklar ve ortalama maliyet]]; `Transaction` (Buy, Completed) yazılır.

## Satım akışı (`SellAssetCommandHandler`)
- Yetersiz ya da bekleyen satım emirlerine ayrılmış varlık için `Yetersiz kripto varlik.`
- Kayma fiyatı **düşürür**; komisyon gelirden kesilir, net tutar cüzdana eklenir.

## Ayrıntılar
- Doğrulama: sembol **desteklenen listede** olmalı, miktar ve fiyat 0'dan büyük ve üst sınırlı (FluentValidation) → [[Doğrulama, hata ve hız sınırı]].
- Kullanıcı kimliği istekten değil JWT'den alınır.
- İşlem ve denetim kaydı (`Buy BTCUSDT` / `Sell BTCUSDT`) aynı `SaveChanges` içinde yazılır → [[Denetim kaydı]].
- Frontend MARKET emirlerini `POST /api/orders` ile gönderiyor; bu uçlar geriye dönük uyumluluk ve testler için duruyor.

## Dikkat
- Kayma `Random.Shared` ile üretilir; testler kesin fiyat yerine aralık/bakiye değişimini doğrular.
- Gelişmiş emir akışındaki piyasa emri kayma uygulamaz; iki yol arasında küçük bir fark vardır.

## Kaynak
`Features/Assets/Commands/*`, `Features/Assets/Validators/*`, `Common/TradingConstants.cs`, `Controllers/TradeController.cs`

## İlgili
- [[İşlem geçmişi]]
- [[Demo cüzdan ve sanal kart]]

← [[TradeTurk Özellikler]]
