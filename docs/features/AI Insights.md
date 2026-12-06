---
tags: [tradeturk, ozellik, frontend, analitik]
durum: kısmen
katman: frontend
guncelleme: 2026-12-06
---
# AI Insights

Dashboard'daki, portföy dağılımına göre risk skoru ve yorum veren kart.

## Ayrıntılar
- **Konsantrasyon** = en büyük varlığın değeri / toplam varlık değeri (%).
- **Risk skoru** = `max(32, round(92 − konsantrasyon / 1,6))` (100 üzerinden; yüksek = daha dengeli).
- **Çeşitlilik**: 2'den fazla aktif varlık varsa "Güçlü", değilse "Zayıf".
- **Yorum**: konsantrasyon %65'i aşarsa o varlıktaki payı belirtip dağılım önerir; aksi halde dengeli olduğunu söyler ve stop-loss / kademeli alım hatırlatır.

## Dikkat
- Bir yapay zekâ modeli kullanılmıyor; tamamen istemcide sabit formüllerle çalışan bir sezgisel (heuristic) hesap. İsim bu yönüyle yanıltıcı olabilir.
- Veri kaynağı [[Portföy özeti]] yanıtıdır; backend'de karşılığı yok.

## Kaynak
`frontend/src/App.tsx` → `AiInsight`

## İlgili
- [[Web arayüzü]]

← [[TradeTurk Özellikler]]
