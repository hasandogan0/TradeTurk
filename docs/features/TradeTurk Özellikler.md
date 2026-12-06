---
tags: [tradeturk, moc]
guncelleme: 2026-12-06
---
# TradeTurk Özellikler

TradeTurk; .NET 10, Clean Architecture/CQRS, SignalR, PostgreSQL, Redis ve React ile yazılmış bir **demo trading platformudur**. Sanal bakiye ile gerçek Binance fiyatları üzerinden alım-satım ve emir denemesi yapılır. Her özelliğin notu `durum` alanıyla işaretlidir; özellik değişince not ve bu liste güncellenir.

Durumlar: `tamamlandı` · `kısmen` (çalışıyor ama eksik/yaklaşık) · `devam ediyor` · `hazır, kullanılmıyor`.

## Hesap ve güvenlik
- [[Kimlik doğrulama]] — Kayıt, giriş, 15 dk JWT, cookie'li refresh token (rotation, yeniden kullanım tespiti), hesap kilidi.
- [[Profil ve ayarlar]] — Profil, tercih edilen para birimi/tema, parola değişimi (oturumları kapatır).
- [[Denetim kaydı]] — Önemli eylemlerin IP ve tarayıcı bilgisiyle, işlemle aynı transaction'da kaydı.
- [[Doğrulama, hata ve hız sınırı]] — FluentValidation, güvenli hata yanıtı, kullanıcı/IP bazlı hız sınırı, güvenlik başlıkları.

## Cüzdan ve portföy
- [[Demo cüzdan ve sanal kart]] — Kayıtta 50.000 USDT ve sanal kart (yalnızca son 4 hane saklanır).
- [[Varlıklar ve ortalama maliyet]] — Sahip olunan kripto ve ağırlıklı ortalama maliyet.
- [[Portföy özeti]] — Toplam değer, dağılım, gerçekleşmemiş PnL. *(günlük/haftalık PnL yaklaşık)*
- [[Portföy geçmişi ve anlık görüntü]] — 5 dk'lık snapshot ve 1D–1Y equity curve.
- [[İşlem geçmişi]] — Gerçekleşen alım/satım kayıtları.

## Alım-satım
- [[Hızlı alım-satım]] — Anlık fiyattan al/sat; kayma %0,05–0,20, komisyon %0,1, isteğe bağlı kayma koruması.
- [[Gelişmiş emirler]] — Market, limit, stop-loss, take-profit; bakiye rezervasyonu, iptal, geçmiş.
- [[Bekleyen emir işçisi]] — 30 sn'de bir, dağıtık kilitle tek instance'ta emirleri gerçekleştirir.
- [[İşlem stratejileri (Floor-Ceiling)]] — Domain'de strateji sınıfları. *(kullanılmıyor)*

## Piyasa verisi
- [[Piyasa verileri]] — 15 sembol, ticker ve fiyat uçları.
- [[Binance proxy ve fiyat sağlayıcı]] — Önbellek, hız koruması, yedek fiyat; Binance/Mock stratejisi.
- [[Canlı fiyat akışı]] — SignalR hub ve Redis backplane.
- [[Önbellek (Redis)]] — Dağıtık önbellek, Redis yoksa bellek içi yedek.

## Arayüz
- [[Web arayüzü]] — Dashboard, cüzdan, geçmiş, ayarlar, TradingView, mobil uyumlu.
- [[AI Insights]] — Risk skoru ve yorum kartı. *(sezgisel hesap, gerçek yapay zekâ değil)*
- [[Bildirimler]] — Emir sahibine özel bildirim + toast çalışıyor; zil paneli boş. *(kısmen)*

## Altyapı ve kalite
- [[Mimari ve CQRS]] — Katmanlar, desenler, akış.
- [[PostgreSQL ve eşzamanlılık]] — SQL Server'dan geçiş, `xmin` eşzamanlılık belirteci. *(devam ediyor)*
- [[Docker, CI-CD ve Render]] — Konteyner, GitHub Actions, Render Blueprint.
- [[Test altyapısı]] — Birim ve entegrasyon testleri, deterministik sahte fiyatlar.

## Güvenlik durumu
`main`'deki Aralık 2026 güvenlik turuyla kapatılanlar (ayrıntı ilgili notlarda): IDOR uçları kaldırıldı ([[Demo cüzdan ve sanal kart]]), hub yalnızca sunucudan istemciye ([[Canlı fiyat akışı]]), JWT kütüphaneye ve zorunlu secret'a geçti, refresh token HttpOnly cookie + yeniden kullanım tespiti + hesap kilidi ([[Kimlik doğrulama]]), bekleyen emirler bakiye rezerve eder ([[Gelişmiş emirler]]), kart numarası saklanmaz, denetim kaydı atomik ([[Denetim kaydı]]), işçiler dağıtık kilitli ([[Bekleyen emir işçisi]]).

## Bilinen eksikler (özet)
1. Günlük/haftalık PnL sabit katsayıyla uydurulmuş → [[Portföy özeti]]
2. Bildirim paneli (zil) statik; bildirimler yalnızca toast olarak görünür, saklanmaz → [[Bildirimler]]
3. `appsettings.json`, `docker-compose.yml` ve kullanım kılavuzu hâlâ SQL Server; `StoreOnlyCardLast4` migration'ı gerçek PostgreSQL'de denenmedi → [[PostgreSQL ve eşzamanlılık]]
4. Kullanılmayan Floor/Ceiling stratejileri → [[İşlem stratejileri (Floor-Ceiling)]]
5. E-posta doğrulama, parola sıfırlama, CAPTCHA/2FA yok → [[Kimlik doğrulama]]
6. Tema ve para birimi tercihi kaydediliyor ama uygulanmıyor → [[Profil ve ayarlar]]

## Yol haritası (README)
E-posta doğrulama ve parola sıfırlama · cihaz/oturum yönetimi · kalıcı bildirim merkezi · grafik katmanları ve kayıtlı düzenler · simülasyonun ötesinde gerçek işlem sağlayıcı soyutlaması.
