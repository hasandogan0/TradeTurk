---
tags: [tradeturk, ozellik, islem, emir]
durum: tamamlandı
katman: Domain / Application
guncelleme: 2026-12-06
---
# Gelişmiş emirler

Market, limit, stop-loss ve take-profit emir tipleri; bekleyen emir defteri, bakiye rezervasyonu, iptal ve geçmiş.

## Uçlar
| Uç | Açıklama |
|---|---|
| `POST /api/orders` | Emir oluştur |
| `GET /api/orders/open` | Bekleyen emirler |
| `GET /api/orders/history` | Geçmiş emirler (sayfalı) |
| `GET /api/orders/{id}` | Tek emir |
| `DELETE /api/orders/{id}` | Bekleyen emri iptal et |

Gövde: `symbol`, `side` (`BUY`/`SELL`), `type` (`MARKET`/`LIMIT`/`STOP_LOSS`/`TAKE_PROFIT`), `quantity`, `price`, `triggerPrice`.

## Emir durumları
`Pending` → `Filled` · `Cancelled` · `Failed` (`PartiallyFilled` enum'da var ama kullanılmıyor).

## Tetiklenme kuralları (`OrderExecutionService.ShouldExecute`)
| Tip | Alım | Satım |
|---|---|---|
| Market | hemen | hemen |
| Limit | fiyat ≤ limit | fiyat ≥ limit |
| Stop-loss | fiyat ≥ tetik | fiyat ≤ tetik |
| Take-profit | fiyat ≤ tetik | fiyat ≥ tetik |

## Doğrulama (`CreateOrderCommandValidator`)
- Sembol desteklenen listede olmalı; yön `BUY`/`SELL`, tip dört değerden biri.
- Miktar > 0 ve en çok 1 milyar; fiyat/tetik fiyatı > 0 ve en çok 10 milyon.
- **Limit** emirde fiyat, **stop-loss / take-profit** emirde tetik fiyatı zorunlu.

## Bakiye rezervasyonu (`OrderReservations`)
- Bekleyen **alım** emirleri `miktar × (limit veya tetik fiyatı) × 1,001` kadar USDT'yi, bekleyen **satım** emirleri ilgili miktarı rezerve eder.
- Yeni emirler ve anlık alım/satım yalnızca **rezerve edilmemiş** kısmı kullanabilir; böylece bakiyenin üstünde emir açılamaz.
- Tetiklenmede bakiye/varlık yetersizse emir `Failed` olur ve bu durum her zaman kaydedilir.

## Ayrıntılar
- Market emir anında gerçekleşir; diğerleri `Pending` olarak deftere girer, fiyat uygunsa yine anında dolabilir.
- Komisyon %0,1 (`TradingConstants`). Gerçekleşme `Transaction` kaydı üretir.
- `Order.Cancel()` yalnızca `Pending` emirde çalışır.
- Her sorgu oturumdaki kullanıcıyla sınırlıdır; başkasının emri `bulunamadi` döner.
- Denetim: `OrderCreate BTCUSDT BUY LIMIT`, `OrderCancel BTCUSDT`; kayıt, emirle aynı işlemde yazılır.

## Kaynak
`Domain/Entities/Order.cs`, `Features/Orders/*` (`OrderReservations.cs`, `Validators/*`), `Controllers/OrdersController.cs`

## İlgili
- [[Bekleyen emir işçisi]]
- [[Hızlı alım-satım]]
- [[İşlem stratejileri (Floor-Ceiling)]]
- [[Web arayüzü]]

← [[TradeTurk Özellikler]]
