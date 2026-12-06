---
tags: [tradeturk, ozellik, kullanici]
durum: tamamlandı
katman: Application
guncelleme: 2026-12-06
---
# Profil ve ayarlar

Kullanıcının kendi bilgilerini görmesi ve güncellemesi, parola değişimi.

## Uçlar
- `GET /api/users/me` — profil.
- `PUT /api/users/me` — ad soyad, e-posta, kullanıcı adı, tercih edilen para birimi, tema.
- `PUT /api/users/me/password` — mevcut ve yeni parola.

## Ayrıntılar
- E-posta küçük harfe çevrilir; başka bir kullanıcıda varsa `Bu email veya kullanici adi zaten kullaniliyor.`
- Varsayılanlar: `PreferredCurrency = USDT`, `ThemePreference = dark`.
- Parola değişiminde mevcut parola doğrulanır (`Mevcut sifre hatali.`) ve yenisi hash'lenir. `PasswordChange` [[Denetim kaydı]]na yazılır.
- Frontend "Ayarlar" sayfasında iki kart vardır: Profil Bilgileri ve Güvenlik; sonuç toast ile gösterilir.

## Dikkat
- Parola değişince mevcut refresh token'lar iptal edilmiyor; diğer oturumlar 14 güne kadar açık kalabilir → [[Kimlik doğrulama]].
- Tema ve para birimi tercihi kaydediliyor ama arayüzde henüz uygulanmıyor (arayüz sabit koyu tema, tutarlar USDT).

## Kaynak
`Features/Users/*`, `Controllers/UsersController.cs`, `Domain/Entities/User.cs`

## İlgili
- [[Web arayüzü]]

← [[TradeTurk Özellikler]]
