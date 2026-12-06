---
tags: [tradeturk, moc]
guncelleme: 2026-12-06
---
# TradeTurk Özellikler

TradeTurk; .NET 10, Clean Architecture/CQRS, SignalR, PostgreSQL, Redis ve React ile yazılmış bir **demo trading platformudur**. Sanal bakiye ile gerçek Binance fiyatları üzerinden alım-satım ve emir denemesi yapılır. Her özelliğin notu `durum` alanıyla işaretlidir; özellik değişince not ve bu liste güncellenir.

Durumlar: `tamamlandı` · `kısmen` (çalışıyor ama eksik/yaklaşık) · `devam ediyor` · `hazır, kullanılmıyor`.

## Hesap ve güvenlik
- [[Kimlik doğrulama]] — Kayıt, giriş, 15 dk JWT, 14 gün refresh token (rotation), çıkışta iptal.
- [[Profil ve ayarlar]] — Profil, tercih edilen para birimi/tema, parola değişimi.
- [[Denetim kaydı]] — Önemli eylemlerin IP ve tarayıcı bilgisiyle kaydı.
- [[Doğrulama, hata ve hız sınırı]] — FluentValidation, tek biçimli hata yanıtı, IP başına 120 istek/dk.

## Cüzdan ve portföy
- [[Demo cüzdan ve sanal kart]] — Kayıtta 50.000 USDT ve maskeli sanal kart.
- [[Varlıklar ve ortalama maliyet]] — Sahip olunan kripto ve ağırlıklı ortalama maliyet.
- [[Portföy özeti]] — Toplam değer, dağılım, gerçekleşmemiş PnL. *(günlük/haftalık PnL yaklaşık)*
- [[Portföy geçmişi ve anlık görüntü]] — 5 dk'lık snapshot ve 1D–1Y equity curve.
- [[İşlem geçmişi]] — Gerçekleşen alım/satım kayıtları.

## Alım-satım
- [[Hızlı alım-satım]] — Anlık fiyattan al/sat; kayma %0,05–0,20, komisyon %0,1.
- [[Gelişmiş emirler]] — Market, limit, stop-loss, take-profit; açık emir, geçmiş, iptal.
- [[Bekleyen emir işçisi]] — 30 sn'de bir koşulu gelen emirleri gerçekleştirir.
- [[İşlem stratejileri (Floor-Ceiling)]] — Domain'de strateji sınıfları. *(kullanılmıyor)*

## Piyasa verisi
- [[Piyasa verileri]] — 15 sembol, ticker ve fiyat uçları.
- [[Binance proxy ve fiyat sağlayıcı]] — Önbellek, hız koruması, yedek fiyat; Binance/Mock stratejisi.
- [[Canlı fiyat akışı]] — SignalR hub ve Redis backplane.
- [[Önbellek (Redis)]] — Dağıtık önbellek, Redis yoksa bellek içi yedek.

## Arayüz
- [[Web arayüzü]] — Dashboard, cüzdan, geçmiş, ayarlar, TradingView, mobil uyumlu.
- [[AI Insights]] — Risk skoru ve yorum kartı. *(sezgisel hesap, gerçek yapay zekâ değil)*
- [[Bildirimler]] — Backend olayı hazır, arayüz paneli boş. *(kısmen)*

## Altyapı ve kalite
- [[Mimari ve CQRS]] — Katmanlar, desenler, akış.
- [[PostgreSQL ve eşzamanlılık]] — SQL Server'dan geçiş, `xmin` eşzamanlılık belirteci. *(devam ediyor)*
- [[Docker, CI-CD ve Render]] — Konteyner, GitHub Actions, Render Blueprint.
- [[Test altyapısı]] — Birim ve entegrasyon testleri, deterministik sahte fiyatlar.

## Bilinen eksikler (özet)
1. `GET /api/wallet/{userId}` ve `/api/assets/{userId}` sahiplik doğrulamıyor → [[Demo cüzdan ve sanal kart]]
2. Günlük/haftalık PnL sabit katsayıyla uydurulmuş → [[Portföy özeti]]
3. Bildirimler arayüze bağlı değil ve herkese yayınlanıyor → [[Bildirimler]]
4. `appsettings.json`, `docker-compose.yml` ve kullanım kılavuzu hâlâ SQL Server → [[PostgreSQL ve eşzamanlılık]]
5. Parola değişince refresh token'lar iptal edilmiyor → [[Profil ve ayarlar]]
6. Kullanılmayan Floor/Ceiling stratejileri → [[İşlem stratejileri (Floor-Ceiling)]]

## Yol haritası (README)
E-posta doğrulama ve parola sıfırlama · cihaz/oturum yönetimi · kalıcı bildirim merkezi · grafik katmanları ve kayıtlı düzenler · simülasyonun ötesinde gerçek işlem sağlayıcı soyutlaması.
