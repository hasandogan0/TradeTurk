---
tags: [tradeturk, ozellik, cuzdan, varlik]
durum: tamamlandı
katman: Domain
guncelleme: 2026-12-06
---
# Varlıklar ve ortalama maliyet

Kullanıcının sahip olduğu kripto varlıkları ve her biri için **ağırlıklı ortalama maliyet**.

## Ayrıntılar
- `Asset`: `UserId`, `WalletId`, `Symbol`, `Amount`, `AverageCost`.
- **Alımda**: `yeniOrtalama = (eskiMiktar × eskiOrtalama + alınanMiktar × fiyat) / toplamMiktar`.
- **Satımda**: miktar düşer; ortalama maliyet **değişmez**. Miktar sıfırlanınca ortalama da sıfırlanır.
- Yetersiz miktarda satış `Yetersiz kripto varlık.` hatasıdır.
- Varlıklar cüzdan uçları üzerinden gelir (`GET /api/wallet/me`); ayrıca `GET /api/assets/me`.
- Sıfır miktarlı varlıklar listelerde ve portföy hesaplarında gösterilmez.
- Bu ortalama maliyet [[Portföy özeti]]ndeki gerçekleşmemiş kâr/zarar hesabının temelidir.

## Dikkat
- `Asset` kaydında satış kârı (gerçekleşmiş PnL) tutulmuyor; yalnızca gerçekleşmemiş PnL hesaplanıyor.
- `GET /api/assets/{userId}` ucu sahiplik doğrulamıyor → ayrıntı [[Demo cüzdan ve sanal kart]] notunda.

## Kaynak
`Domain/Entities/Asset.cs`, `Features/Assets/Queries/*`, `Controllers/AssetsController.cs`

## İlgili
- [[Hızlı alım-satım]]
- [[Gelişmiş emirler]]

← [[TradeTurk Özellikler]]
