---
tags: [tradeturk, ozellik, signalr, bildirim]
durum: kısmen
katman: Infrastructure / frontend
guncelleme: 2026-12-06
---
# Bildirimler

Bekleyen emir gerçekleşince kullanıcıya haber verme. Backend tarafı hazır, arayüz tarafı henüz bağlı değil.

## Backend (hazır)
- `PendingOrderWorker`, en az bir emir gerçekleştiğinde `ReceiveNotification` olayını yayınlar:
  `{ type: "order", message: "N bekleyen emir gerceklesti.", createdAt }`.
- Olay `Clients.All` ile **tüm bağlı istemcilere** gider → [[Bekleyen emir işçisi]].

## Frontend (eksik)
- Başlıktaki zil butonu bir panel açar ama panel her zaman "Henüz yeni bildirim yok." gösterir.
- `ReceiveNotification` olayına abone olan bir kod yok.

## Yapılacaklar
- Bildirimi kullanıcıya özel yapmak: hub'a kimlik doğrulama ekleyip `Clients.User(userId)` ile göndermek. Şu haliyle herkes başkasının "emir gerçekleşti" bilgisini görürdü.
- Bildirimleri veritabanında saklayan kalıcı bildirim merkezi (README yol haritasında var).
- Mesajda sembol, yön ve fiyat bilgisi.

## Kaynak
`BackgroundJobs/PendingOrderWorker.cs`, `frontend/src/App.tsx`

## İlgili
- [[Canlı fiyat akışı]]
- [[Web arayüzü]]

← [[TradeTurk Özellikler]]
