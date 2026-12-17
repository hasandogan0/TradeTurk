---
tags: [tradeturk, ozellik, portfoy, analitik]
durum: kısmen
katman: Application
guncelleme: 2026-12-06
---
# Portföy özeti

Kullanıcının toplam portföy değeri, varlık dağılımı ve kâr/zarar özeti. Uç: `GET /api/portfolio/summary/me`.

## Dönen alanlar
- `availableUsdt`, `totalAssetValue`, `totalPortfolioValue` (= USDT + varlık değeri)
- `totalPnl` = varlık değeri − maliyet tabanı; `unrealizedPnl` ile aynıdır
- `assetAllocation[]`: sembol, miktar, ortalama maliyet, güncel fiyat, değer, gerçekleşmemiş PnL, **portföy yüzdesi**
- `bestPerformer` / `worstPerformer`: PnL'ye göre en iyi ve en kötü varlık

## Ayrıntılar
- Güncel fiyat alınamazsa varlık ortalama maliyetiyle değerlenir.
- Yüzdeler portföy toplamına (USDT dahil) göre hesaplanır.
- Frontend'de "Akıllı Varlık Yönetimi" bölümünü ve [[AI Insights]] kartını besler.

## Dikkat (eksik)
- `dailyPnl` ve `weeklyPnl` **gerçek bir geçmiş hesabı değil**; toplam PnL'nin sabit katsayıyla (×0,12 ve ×0,36) çarpımıdır. Gerçek değerler için [[Portföy geçmişi ve anlık görüntü]] kayıtlarından fark alınmalı.

## Kaynak
`Features/Portfolio/Queries/GetPortfolioSummaryQueryHandler.cs`, `DTOs/PortfolioDtos.cs`, `Controllers/PortfolioController.cs`

## İlgili
- [[Varlıklar ve ortalama maliyet]]

← [[TradeTurk Özellikler]]
