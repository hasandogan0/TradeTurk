---
tags: [tradeturk, ozellik, frontend]
durum: tamamlandı
katman: frontend
guncelleme: 2026-12-06
---
# Web arayüzü

React 19 + TypeScript + Vite + Tailwind ile yazılmış trading terminali. Tüm arayüz `frontend/src/App.tsx` içinde; API katmanı `api.ts`.

## Teknolojiler
React Query (veri çekme/önbellek), axios, `@microsoft/signalr`, zod (form doğrulama), lucide-react (ikonlar).

## Sayfalar
- **Dashboard**: ticker şeridi, canlı piyasa listesi (watchlist), TradingView grafiği, işlem emri paneli, portföy performans grafiği, varlık yönetimi, [[AI Insights]], açık/geçmiş emir tabloları, son işlemler.
- **Cüzdanım**: bakiye, varlıklar, maskeli sanal kart → [[Demo cüzdan ve sanal kart]].
- **Geçmiş**: işlem tablosu → [[İşlem geçmişi]].
- **Ayarlar**: profil ve güvenlik → [[Profil ve ayarlar]].
- **Giriş / Kayıt** ekranı → [[Kimlik doğrulama]].

## Özellikler
- **Watchlist**: arama (sembol/ad), favori yıldızı. Favoriler yalnızca bellekte tutulur, sayfa yenilenince varsayılana döner.
- **İşlem emri paneli**: Al/Sat, Market / Limit / Stop-Loss / Take-Profit; tahmini komisyon (%0,1) ve toplam anlık gösterilir; alan doğrulama mesajları Türkçe.
- **TradingView** grafiği iframe ile gömülür.
- **Canlı veri**: SignalR + 30 sn'lik REST yedeği → [[Canlı fiyat akışı]]. Açık emirler 15 sn, geçmiş emirler 30 sn aralıkla yenilenir.
- **Toast** bildirimleri (başarı/hata), mobil için alt gezinme ve açılır menü.
- **Oturum**: `sessionStorage`, 401'de otomatik refresh, başarısızsa çıkış.
- İşlem sonrası ilgili sorgular (`wallet`, `transactions`, `portfolio-summary`, `orders-*`, `portfolio-history`) geçersiz kılınıp yenilenir.

## Dikkat
- Tek dosyada ~1000 satır; sayfa/bileşenlere ayrılması bakımı kolaylaştırır.
- Başlıktaki zil paneli şimdilik hep boş → [[Bildirimler]].

## Kaynak
`frontend/src/App.tsx`, `api.ts`, `types.ts`, `config.ts` (`VITE_API_BASE_URL`)

← [[TradeTurk Özellikler]]
