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
- Varlıklar `GET /api/wallet/me` ve `GET /api/assets/me` ile gelir; başkasının varlığını okutan `{userId}` ucu kaldırıldı.
- Sıfır miktarlı varlıklar listelerde ve portföy hesaplarında gösterilmez.
- Bekleyen satım emirleri ilgili miktarı **rezerve eder**; rezerve kısım yeni satışlarda kullanılamaz → [[Gelişmiş emirler]].
- Ortalama maliyet, [[Portföy özeti]]ndeki gerçekleşmemiş kâr/zarar hesabının temelidir.

## Dikkat
- Satış kârı (gerçekleşmiş PnL) tutulmuyor; yalnızca gerçekleşmemiş PnL hesaplanıyor.

## Kaynak
`Domain/Entities/Asset.cs`, `Features/Assets/Queries/*`, `Controllers/AssetsController.cs`

## İlgili
- [[Hızlı alım-satım]]
- [[Demo cüzdan ve sanal kart]]

← [[TradeTurk Özellikler]]
