# Testing

TRadeTurk uses xUnit, FluentAssertions and `WebApplicationFactory`.

## Principles

- No tests call the real Binance API.
- Integration tests replace price providers with deterministic fakes.
- Authenticated endpoints are tested with JWT tokens from the real login flow.
- User-owned resources are checked through `/me` endpoints to avoid frontend-supplied `userId`.

## Commands

```bash
dotnet build TRadeTurk.slnx --no-restore
dotnet test TRadeTurk.slnx --no-build --no-restore
cd frontend
npm test
npm run build
```

## Covered Areas

- registration creates wallet and virtual card
- login returns access and refresh tokens
- wallet, transactions and portfolio endpoints are authenticated
- buy/sell updates wallet and assets
- market endpoints return supported symbols and deterministic tickers
- advanced order endpoints create, list and cancel orders
- portfolio history endpoint returns authenticated user snapshot data
- security hardening: removed `userId` routes, unsigned/malformed tokens, account lockout, refresh token reuse,
  password policy and session revocation, foreign logout, unsupported symbols, balance/asset reservation,
  slippage guard, security headers and health check
- pending order processing (failed orders persisted, own reservation used on execution)
- refresh cookie flow (HttpOnly cookie, CSRF header, rotation), database-side paging, atomic audit logging,
  card number minimisation, Swagger bearer scheme, generic error responses
- login lockout per account + IP and per account, distributed lock fallback
- frontend (Vitest): password/trade schemas, in-memory token store, single-flight session restore
