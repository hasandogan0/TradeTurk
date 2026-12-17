---
tags: [tradeturk, ozellik, islem]
durum: tamamlandı
katman: Application
guncelleme: 2026-12-06
---
# İşlem geçmişi

Kullanıcının gerçekleşmiş alım/satım hareketlerinin listesi. Uç: `GET /api/transactions/me?page=1&pageSize=50`.

Liste **veritabanı tarafında sayfalanır**: varsayılan sayfa boyutu 50, en çok 100 (`Paging`). Emir geçmişi (`/api/orders/history`) de aynı sayfalamayı kullanır.

## Ayrıntılar
- `Transaction` alanları: tür (`Deposit`, `Withdrawal`, `Buy`, `Sell`), durum (`Pending`, `Completed`, `Failed`), sembol, miktar, fiyat, **komisyon**, **kayma**.
- Liste en yeniden eskiye sıralanır; `total = miktar × fiyat` hesaplanıp döner.
- Hem [[Hızlı alım-satım]] hem de [[Gelişmiş emirler]] gerçekleşmeleri aynı tabloya yazılır.
- Frontend'de "İşlem Geçmişi" sayfası ve dashboard'daki "Son İşlemler" kartı bu veriyi gösterir.

## Dikkat
- `Deposit` / `Withdrawal` türleri tanımlı ama bu türlerde işlem üreten bir akış henüz yok.
- DTO'da komisyon ve kayma alanları dönmüyor; yalnızca tür, sembol, miktar, fiyat, toplam, durum ve zaman var.

## Kaynak
`Domain/Entities/Transaction.cs`, `Features/Transactions/Queries/*`, `Controllers/TransactionsController.cs`

## İlgili
- [[Demo cüzdan ve sanal kart]]

← [[TradeTurk Özellikler]]
