# API Endpoints

## Auth

- `POST /api/auth/register`
- `POST /api/auth/login`
- `POST /api/auth/refresh`
- `POST /api/auth/logout`

## Users

- `GET /api/users/me`
- `PUT /api/users/me`
- `PUT /api/users/me/password`

## Wallet

- `GET /api/wallet/me`
- `GET /api/assets/me`

User-owned resources are only available through `/me` endpoints; routes that accepted a `userId` were removed.

## Health

- `GET /health`

## SignalR

- Hub: `/priceHub` (server-to-client only).
- Events: `ReceivePriceUpdate`, `ReceiveTickerUpdate`, `ReceiveNotification`.
- Pass the access token as `access_token` query parameter (`accessTokenFactory` in the JS client) to receive your own order notifications.

## Markets

- `GET /api/markets/symbols`
- `GET /api/markets/tickers`
- `GET /api/prices/{symbol}`

## Trading

- `POST /api/trade/buy`
- `POST /api/trade/sell`

Body:

```json
{
  "symbol": "BTCUSDT",
  "amount": 0.1,
  "requestedPrice": 50000,
  "maxSlippagePercent": 2
}
```

`maxSlippagePercent` is optional (0-10). When set, the trade is rejected if the executed price
deviates from `requestedPrice` by more than that percentage. Only supported market symbols are accepted.
Pending orders reserve balance/assets, so instant trades can only use the unreserved part.

## Advanced Orders

- `POST /api/orders`
- `GET /api/orders/open`
- `GET /api/orders/history`
- `GET /api/orders/{id}`
- `DELETE /api/orders/{id}`

Order create body:

```json
{
  "symbol": "BTCUSDT",
  "side": "BUY",
  "type": "LIMIT",
  "quantity": 0.1,
  "price": 50000,
  "triggerPrice": null
}
```

## Portfolio

- `GET /api/portfolio/summary/me`
- `GET /api/portfolio/history/me?range=7D`

Supported ranges: `1D`, `7D`, `1M`, `3M`, `1Y`.

## Transactions

- `GET /api/transactions/me`
