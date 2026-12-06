---
tags: [tradeturk, ozellik, signalr, bildirim]
durum: kısmen
katman: Infrastructure / frontend
guncelleme: 2026-12-06
---
# Bildirimler

Bekleyen emir gerçekleşince ya da başarısız olunca emrin sahibine haber verme.

## Çalışan kısım
- `PendingOrderWorker` her gerçekleşen/başarısız emir için yalnızca **emrin sahibine** `ReceiveNotification` olayı gönderir (`Clients.User(userId)`):
  `{ type: "order", orderId, status, message, createdAt }`.
- Mesajlar emir bazlıdır: "BTCUSDT BUY emriniz gerceklesti." ya da "... yetersiz bakiye nedeniyle gerceklestirilemedi."
- Kullanıcı eşlemesi için hub bağlantısı JWT ile kimliklendirilir → [[Canlı fiyat akışı]].
- Frontend olaya abone: gelen mesajı **toast** olarak gösterir (`FILLED` yeşil, diğerleri kırmızı) ve cüzdan, işlemler, açık/geçmiş emirler ve portföy sorgularını yeniler.

## Eksik kısım
- Başlıktaki zil paneli hâlâ statik: her zaman "Henüz yeni bildirim yok." gösterir. Bildirimler listede **biriktirilmiyor**; kaçırılan toast tekrar görülemez.
- Bildirimler veritabanında saklanmıyor (README yol haritasındaki "kalıcı bildirim merkezi").

## Kaynak
`BackgroundJobs/PendingOrderWorker.cs`, `frontend/src/App.tsx`

## İlgili
- [[Bekleyen emir işçisi]]
- [[Web arayüzü]]

← [[TradeTurk Özellikler]]
