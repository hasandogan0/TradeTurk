---
tags: [tradeturk, ozellik, islem, emir]
durum: tamamlandı
katman: Domain / Application
guncelleme: 2026-12-06
---
# Gelişmiş emirler

Market, limit, stop-loss ve take-profit emir tipleri; bekleyen emir defteri, iptal ve geçmiş.

## Uçlar
| Uç | Açıklama |
|---|---|
| `POST /api/orders` | Emir oluştur |
| `GET /api/orders/open` | Bekleyen emirler |
| `GET /api/orders/history` | Geçmiş emirler |
| `GET /api/orders/{id}` | Tek emir |
| `DELETE /api/orders/{id}` | Bekleyen emri iptal et |

Gövde: `symbol`, `side` (`BUY`/`SELL`), `type` (`MARKET`/`LIMIT`/`STOP_LOSS`/`TAKE_PROFIT`), `quantity`, `price`, `triggerPrice`.

## Emir durumları
`Pending` → `Filled` · `Cancelled` · `Failed` (`PartiallyFilled` enum'da var ama henüz kullanılmıyor).

## Tetiklenme kuralları (`OrderExecutionService.ShouldExecute`)
| Tip | Alım | Satım |
|---|---|---|
| Market | hemen | hemen |
| Limit | fiyat ≤ limit | fiyat ≥ limit |
| Stop-loss | fiyat ≥ tetik | fiyat ≤ tetik |
| Take-profit | fiyat ≤ tetik | fiyat ≥ tetik |

## Ayrıntılar
- Market emir oluşturulurken anında gerçekleşir; diğerleri `Pending` olarak deftere girer ve fiyat uygunsa yine anında dolabilir.
- **Ön kontrol**: alımda `miktar × fiyat × 1,001` kadar USDT, satımda yeterli varlık aranır. Bakiye **rezerve edilmez**; kontrol hem oluşturmada hem tetiklenmede tekrarlanır, tetiklenmede yetersizse emir `Failed` olur.
- Komisyon %0,1 (hızlı alım-satımla aynı). Gerçekleşme `Transaction` kaydı üretir.
- `Order.Cancel()` yalnızca `Pending` emirde çalışır; dolmuş emri iptal etme `Sadece bekleyen emirler iptal edilebilir.` hatası verir.
- Her sorgu oturumdaki kullanıcıyla sınırlıdır; başkasının emri `bulunamadi` döner (`User_ShouldNotSeeAnotherUsersOrder` testi).
- Denetim kayıtları: `OrderCreate BTCUSDT BUY LIMIT`, `OrderCancel BTCUSDT`.

## Dikkat
- Emir komutları için ayrı FluentValidation sınıfı yok; kurallar `Order` entity'sinin yapıcısında ve handler'da.

## Kaynak
`Domain/Entities/Order.cs`, `Features/Orders/*`, `Controllers/OrdersController.cs`

## İlgili
- [[Bekleyen emir işçisi]]
- [[Hızlı alım-satım]]
- [[İşlem stratejileri (Floor-Ceiling)]]
- [[Web arayüzü]] (işlem emri paneli ve emir tabloları)

← [[TradeTurk Özellikler]]
