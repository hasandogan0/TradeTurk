---
tags: [tradeturk, ozellik, devops]
durum: tamamlandı
katman: altyapı
guncelleme: 2026-12-06
---
# Docker, CI/CD ve Render

Konteynerleştirme, GitHub Actions ile derleme/test/yayın ve Render üzerinde demo dağıtımı.

## Docker
- `Dockerfile`: çok aşamalı; .NET 10 (preview) SDK ile `publish`, `aspnet:10.0-preview` imajında `:8080` üzerinde çalışır.
- `frontend/Dockerfile`: statik çıktıyı sunar (compose'da `:5173`).
- `docker-compose.yml`: `redis`, `sqlserver`, `api` (`:5129`), `frontend` (`:5173`). Ortam değişkenleri: `JWT_SECRET`, `REDIS_CONNECTION`, `SQLSERVER_PASSWORD`.
- **Eksik**: compose hâlâ SQL Server içeriyor; uygulama PostgreSQL'e geçti → [[PostgreSQL ve eşzamanlılık]].

## CI (`.github/workflows/ci.yml`)
`main`'e push ve PR'da: .NET restore → build → test, ardından Node 22 ile `npm ci` ve frontend build.

## CD (`.github/workflows/cd.yml`)
`v*.*.*` etiketi (ya da elle tetikleme) ile imajı **ghcr.io**'ya `semver` ve `latest` etiketleriyle gönderir; etiket varsa GitHub Release oluşturur.

## Render (`render.yaml` Blueprint)
- `tradeturk-api` (Docker web servisi, Frankfurt, free), `tradeturk-redis` (Key Value), `tradeturk-frontend` (statik site), `tradeturk-db` (PostgreSQL).
- API'ye bağlantı dizesi ve Redis adresi otomatik verilir; `Jwt__Secret` üretilir; `Frontend__BaseUrl` / `VITE_API_BASE_URL` karşılıklı ayarlıdır.
- Ücretsiz PostgreSQL **30 gün sonra** silinir; ücretsiz servisler boşta uyuyabilir (ilk istek yavaş).

## Kaynak
`Dockerfile`, `docker-compose.yml`, `render.yaml`, `.github/workflows/*`

## İlgili
- [[Önbellek (Redis)]]
- [[Test altyapısı]]

← [[TradeTurk Özellikler]]
