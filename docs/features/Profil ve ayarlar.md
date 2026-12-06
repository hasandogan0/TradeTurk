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
- E-posta küçük harfe çevrilir; başka kullanıcıda varsa `Bu email veya kullanici adi zaten kullaniliyor.`
- Varsayılanlar: `PreferredCurrency = USDT`, `ThemePreference = dark`.
- `UpdateCurrentUserCommandValidator`: e-posta biçimi, kullanıcı adı uzunluğu, izin verilen para birimi/tema değerleri ve alan uzunlukları (veritabanı sınırlarıyla uyumlu).
- **Parola değişimi**: mevcut parola doğrulanır (`Mevcut sifre hatali.`); yeni parola ortak politikaya uymalı (8–128 karakter, büyük/küçük harf, rakam) ve eskisiyle aynı olamaz.
- Parola değişince kullanıcının **tüm refresh token'ları iptal edilir**; diğer oturumlar kapanır → [[Kimlik doğrulama]].
- `PasswordChange`, değişiklikle aynı işlemde [[Denetim kaydı]]na yazılır.
- Frontend "Ayarlar" sayfasında Profil Bilgileri ve Güvenlik kartları vardır; sonuç toast ile gösterilir.

## Dikkat
- Tema ve para birimi tercihi kaydediliyor ama arayüzde henüz uygulanmıyor (sabit koyu tema, tutarlar USDT).
- Profil güncelleme denetlenmiyor.

## Kaynak
`Features/Users/*`, `Controllers/UsersController.cs`, `Domain/Entities/User.cs`

## İlgili
- [[Web arayüzü]]

← [[TradeTurk Özellikler]]
