---
tags: [tradeturk, ozellik, devops]
durum: tamamlandı
katman: altyapı
guncelleme: 2026-12-06
---
# Docker, CI/CD ve Render

Konteynerleştirme, GitHub Actions ile derleme/test/tarama/yayın ve Render üzerinde demo dağıtımı.

## Docker
- `Dockerfile`: çok aşamalı; kararlı **.NET 10** SDK/aspnet imajları, `:8080`, **root olmayan** kullanıcı (`USER $APP_UID`). `.dockerignore` var.
- `frontend/Dockerfile`: Node 22 ile derler, **`nginx-unprivileged`** ile sunar.
- `frontend/nginx.conf`: CSP, `X-Frame-Options`, `X-Content-Type-Options`, `Referrer-Policy`, `Permissions-Policy` ve SPA yönlendirmesi.
- `docker-compose.yml`: `redis` (**`requirepass`**, host'a port açılmaz), `postgres` (PostgreSQL 16, sağlık kontrollü), `api`, `frontend`. Şifreler (`REDIS_PASSWORD`, `POSTGRES_PASSWORD`, `JWT_SECRET`) **zorunlu** (`${VAR:?}`), varsayılan yok; ortam `Production`.
- Veritabanı da Redis gibi yalnızca compose ağından erişilebilir; API, veritabanı sağlıklı olunca başlar → [[PostgreSQL ve eşzamanlılık]].

## CI (`.github/workflows/ci.yml`)
`main`'e push, PR ve elle tetikleme (`workflow_dispatch`): .NET restore → build → **NuGet açık taraması** (`dotnet list package --vulnerable`) → test; sonra Node 22 ile `npm ci`, **`npm audit`**, **Vitest** (`npm test`) ve frontend build.

## CD (`.github/workflows/cd.yml`)
`v*.*.*` etiketi ya da elle tetikleme: **API** ve **frontend** imajlarını `ghcr.io`'ya `semver` ve `latest` etiketleriyle gönderir; etiket varsa GitHub Release oluşturur.

## Dependabot
`nuget`, `npm`, `github-actions` ve `docker` için güncelleme takibi.

## Render (`render.yaml` Blueprint)
- `tradeturk-api` (Docker web servisi, Frankfurt, free), `tradeturk-redis` (Key Value), `tradeturk-frontend` (statik site), `tradeturk-db` (PostgreSQL).
- Bağlantı dizesi ve Redis adresi otomatik verilir; `Jwt__Secret` üretilir (secret artık zorunlu olduğu için bu şart); `Frontend__BaseUrl` / `VITE_API_BASE_URL` karşılıklı ayarlıdır.
- Ücretsiz PostgreSQL **30 gün sonra** silinir; ücretsiz servisler boşta uyuyabilir.

## Kaynak
`Dockerfile`, `frontend/Dockerfile`, `frontend/nginx.conf`, `docker-compose.yml`, `render.yaml`, `.github/*`

## İlgili
- [[Önbellek (Redis)]]
- [[Test altyapısı]]

← [[TradeTurk Özellikler]]
