# TRadeTurk

[![Build](https://github.com/hasandogan0/TradeTurk/actions/workflows/ci.yml/badge.svg?branch=main&label=build)](https://github.com/hasandogan0/TradeTurk/actions/workflows/ci.yml)
[![Tests](https://github.com/hasandogan0/TradeTurk/actions/workflows/ci.yml/badge.svg?branch=main&label=tests)](https://github.com/hasandogan0/TradeTurk/actions/workflows/ci.yml)
[![CD](https://github.com/hasandogan0/TradeTurk/actions/workflows/cd.yml/badge.svg)](https://github.com/hasandogan0/TradeTurk/actions/workflows/cd.yml)

TRadeTurk is a premium fintech/trading platform demo built with .NET, Clean Architecture, CQRS, SignalR, React and live Binance market data. It provides a demo wallet, virtual card, multi-market trading, advanced order tickets, portfolio analytics and real-time dashboard experiences.

## Features

- JWT authentication (JwtBearer) with HttpOnly-cookie refresh token rotation, reuse detection and logout revoke
- Automatic 50,000 USDT demo wallet and masked virtual card on registration
- Multi-market watchlist for BTC, ETH, BNB, SOL, XRP, ADA, DOGE, AVAX, DOT, LINK, MATIC, LTC, TRX, ATOM and NEAR
- Market, limit, stop-loss and take-profit order flow
- Open orders, order history and cancel pending order support
- Wallet, assets, transactions and portfolio summary screens
- Portfolio snapshot worker and historical equity curve endpoint
- SignalR live price, ticker and order notifications
- Binance proxy service with cache, rate-limit protection and deterministic fallback for tests/demo
- Responsive React dashboard with TradingView chart, premium fintech cards and mobile bottom navigation
- Docker, docker-compose and GitHub Actions CI workflow
- Security hardening: account lockout, refresh token reuse detection, balance reservation for pending orders, security headers. See [docs/guvenlik-aciklari-ve-iyilestirmeler.md](docs/guvenlik-aciklari-ve-iyilestirmeler.md)

## Architecture

TRadeTurk follows Clean Architecture:

```text
Domain -> Application -> Infrastructure -> WebAPI
```

- `Domain`: entities, enums and core business rules. It knows nothing about EF Core, controllers, JWT, SignalR or Binance.
- `Application`: CQRS commands/queries, DTOs and abstractions.
- `Infrastructure`: EF Core, repositories, unit of work, Binance proxy, token services and background workers.
- `WebAPI`: controllers, middleware, authentication scheme, CORS, rate limiting and SignalR endpoint.
- `frontend`: React + TypeScript + Tailwind trading terminal.

See [docs/architecture.md](docs/architecture.md) for the longer version.

## Tech Stack

- .NET 10, ASP.NET Core, EF Core, MediatR, FluentValidation
- PostgreSQL, Unit of Work, optimistic concurrency via the `xmin` system column
- SignalR for live updates with a Redis backplane for horizontal scaling
- React, TypeScript, TanStack Query, Tailwind, Lucide Icons
- Binance API through Proxy Pattern and strategy-based price providers
- xUnit, FluentAssertions, WebApplicationFactory integration tests

## Setup

```bash
dotnet restore TRadeTurk.slnx
dotnet build TRadeTurk.slnx
dotnet test TRadeTurk.slnx
dotnet run --project src/TRadeTurk.WebAPI
```

Frontend:

```bash
cd frontend
npm install
npm run dev
```

`dotnet run` uses the Development profile, which includes a local-only JWT secret in
`appsettings.Development.json`. In any other environment the API refuses to start unless
`Jwt__Secret` (at least 32 bytes) is provided.

Default local URLs:

- API: `http://localhost:5129`
- Frontend: `http://localhost:5173`
- SignalR: `/priceHub`
- Health check: `/health`

## Docker

```bash
cp .env.example .env
cp frontend/.env.example frontend/.env
docker compose up --build
```

Every value in `.env` is required (PostgreSQL password, JWT secret, Redis password); compose refuses
to start with a missing value. Redis and PostgreSQL are only reachable inside the compose network.

The Docker stack includes Redis for distributed Binance price and ticker caching. If Redis is unavailable, the API falls back to in-memory caching.

## Live demo deployment

The repository includes a Render Blueprint in [`render.yaml`](render.yaml) for the API, frontend, PostgreSQL and Redis-compatible Key Value services. In Render, choose **New > Blueprint**, connect this repository, and apply the Blueprint. The free PostgreSQL database expires after 30 days and free services may spin down when idle.

## API

Endpoint details are documented in [docs/api-endpoints.md](docs/api-endpoints.md).

## Testing

Tests avoid real Binance calls. Integration tests replace price and market services with deterministic fakes.

```bash
dotnet test TRadeTurk.slnx
cd frontend
npm test
npm run build
```

See [docs/testing.md](docs/testing.md).

## Roadmap

- Email verification and password reset flows
- Device/session management UI
- Persisted notification center
- Advanced chart overlays and saved layouts
- Live trading provider abstraction beyond simulated execution
