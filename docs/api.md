# API guide

Base URL: `http://localhost:5050`. In development, open `/swagger` for interactive documentation or `/swagger/v1/swagger.json` for OpenAPI. A generated snapshot is in `docs/openapi.json`.

All mutations require `Content-Type: application/json` and `X-TradeSphere-Client: web`. Next.js forwards `/api/*` to ASP.NET Core. Swagger’s interceptor supplies the client header. No cross-origin CORS permissions are granted. Login and registration set a signed JWT in an HttpOnly, SameSite=Strict cookie; browser fetches use the same frontend origin. Logout revokes all of that user’s JWT sessions through the Identity security stamp. Two-hour sessions require a new login after expiry. The API also validates JWTs supplied with `Authorization: Bearer`.

| Method | Route | Access |
| --- | --- | --- |
| POST | `/api/auth/register` | Public |
| POST | `/api/auth/login` | Public |
| POST | `/api/auth/logout` | Authenticated |
| GET | `/api/auth/me` | Authenticated |
| PUT | `/api/auth/profile` | Authenticated |
| GET | `/api/assets`, `/api/assets/{id}` | Authenticated |
| POST | `/api/assets` | Admin |
| PUT, DELETE | `/api/assets/{id}` | Admin |
| GET | `/api/categories`, `/api/categories/{id}` | Authenticated |
| POST | `/api/categories` | Admin |
| PUT, DELETE | `/api/categories/{id}` | Admin |
| GET | `/api/market/assets/{id}/quote`, `/api/market/assets/{id}/candles` | Authenticated |
| GET | `/api/portfolio`, `/api/portfolio/activity` | Own data |
| GET, POST | `/api/transactions` | Own data |
| GET | `/api/admin/dashboard`, `/api/admin/users` | Admin |
| PUT | `/api/admin/users/{id}` | Admin |
| GET | `/health` | Public; 200 healthy or 503 database unavailable |

Example requests:

```bash
curl -i -c cookies.txt http://localhost:5050/api/auth/login \
  -H 'Content-Type: application/json' -H 'X-TradeSphere-Client: web' \
  -d '{"email":"demo@tradesphere.local","password":"UserDemo123!"}'

curl -b cookies.txt 'http://localhost:5050/api/assets?search=apple&categoryId=1&sortBy=price&direction=desc&page=1&pageSize=5'

curl -b cookies.txt http://localhost:5050/api/transactions \
  -H 'Content-Type: application/json' -H 'X-TradeSphere-Client: web' \
  -d '{"assetId":1,"quantity":"0.25","type":"Buy"}'

curl -b cookies.txt 'http://localhost:5050/api/transactions?type=Buy&from=2026-01-01T00%3A00%3A00Z&to=2026-12-31T23%3A59%3A59Z&sortBy=amount&direction=desc&pageSize=5'

curl -b cookies.txt http://localhost:5050/api/auth/logout \
  -H 'Content-Type: application/json' -H 'X-TradeSphere-Client: web' -d '{}'
```

Asset sorts: `name`, `price`, `date`. Transaction sorts: `date`, `amount`. Directions: `asc`, `desc`. Pages are 1-based, page size 1–100; default 10. Dates are inclusive UTC instants; the frontend converts local calendar selections to UTC day boundaries. A deterministic ID tie-breaker stabilizes pagination.

Display names must contain at least two characters after trimming surrounding whitespace; whitespace-padded single-character names return 400.

Numeric request values accept JSON decimals or decimal strings. The trade UI sends the quantity string intact, and backend monetary calculations use C# `decimal`. Display calculations use JavaScript numbers for estimates; the persisted execution total is authoritative. Monetary precision is four decimal places; quantities support eight. Totals round to four places away from zero; trades rounding to zero are rejected. Weighted average purchase costs use eight decimal places. A fully sold position is removed.

Failed requests return ProblemDetails: validation/business errors 400, missing authentication 401, wrong role 403, missing record 404, uniqueness/reference/concurrency conflicts 409, rate limit 429, and unexpected failures 500. Deadlocks roll back the entire trade and return 409; refresh and deliberately retry. The service does not automatically retry a potentially submitted order.

Users are deactivated rather than deleted so financial history remains intact. Assets with trades/holdings and categories containing assets cannot be deleted. Admin role/access changes revoke existing sessions. Administrators cannot demote/deactivate themselves or remove the last active administrator.

## Market data endpoints

`GET /api/market/assets/{id}/quote` returns `symbol`, decimal `price`, `source`, `retrievedAt`, optional `marketTimestamp`, optional `isMarketOpen`, `refreshSeconds`, and `isLive`. `Manual` responses are explicitly non-live. Crypto uses Kraken public USD ticker data; stocks/ETFs use Twelve Data only when a key is configured. Asset records also expose `priceSource`, `priceUpdatedAt`, and `liveProvider`.

`GET /api/market/assets/{id}/candles?range=1D` returns a source-tagged, timestamped OHLC history. Allowed ranges are `1D`, `1W`, `1M`, `1Y`. Candles contain Unix UTC `time`, decimal `open`, `high`, `low`, `close`, and `volume`. They are ordered and deduplicated. Invalid ranges return 400; disconnected or failing providers return 503. History is never synthesized from seed prices.

External data is read before trade database locks are acquired. Connected orders reject stale/mismatched/invalid quotes and provider failures with 503. Manual pricing remains available for unconnected assets; connected assets never silently fall back to it. Trade totals are still derived entirely in C# and committed atomically. Cache keys are provider/symbol/range scoped, with serialized cache misses and paced provider calls. `PriceUpdatedAt` records retrieval time, not necessarily the exchange's trade timestamp.
