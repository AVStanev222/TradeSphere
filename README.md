# TradeSphere

A full-stack simulated trading platform built with **ASP.NET Core 10, C#, Entity Framework Core, SQL Server, Identity/JWT, and Next.js 16 with TypeScript, Tailwind CSS, shadcn/ui components, Recharts, and TradingView Lightweight Charts**.

Users can register, explore stocks/crypto/ETFs, buy and sell with virtual USD, and review their portfolio and transaction history. Administrators manage assets, categories, roles, and account access. All financial operations run on the backend inside SQL Server transactions. Live crypto quotes and OHLC charts come from Kraken; stocks/ETFs can be connected through Twelve Data. Trading always uses virtual funds.

## Quick start with Docker

Install Docker Engine with Compose, or Docker Desktop. Allocate at least 4 GB of memory. SQL Server’s container is x86-64; this compose file requests `linux/amd64`. On Apple Silicon, use Docker Desktop’s supported x86 emulation/Rosetta configuration; SQL Server container emulation can be unreliable. A remote SQL Server on Windows/Linux is an alternative. The project always uses SQL Server.

If Docker Desktop is installed but your existing terminal reports `command not found: docker`, reopen Terminal or refresh that terminal's PATH:

```bash
export PATH="$HOME/.docker/bin:$PATH"
docker --version
```

Start Docker Desktop and wait for the engine to be running, then continue.

From the repository root:

```bash
cp .env.example .env
docker compose up --build
```

The SQL Server health check runs first; the API then applies EF migrations and seeds the database automatically. The first build/start can take a few minutes.

- Frontend: **http://localhost:3000**
- API: **http://localhost:5050**
- Swagger: **http://localhost:5050/swagger**
- Database health: **http://localhost:5050/health**

Local demo accounts (development seeding only):

| Role | Email | Password |
| --- | --- | --- |
| User | `demo@tradesphere.local` | `UserDemo123!` |
| Admin | `admin@tradesphere.local` | `AdminDemo123!` |

New accounts receive **$10,000 virtual USD** by default. Set `STARTING_BALANCE` in `.env` before creating accounts to change it. Changing this value does not rewrite existing wallets. Seed users also start with an empty portfolio, so every holding and chart point comes from an executed backend trade.

```bash
docker compose down             # stop; database volume is preserved
docker compose logs api         # inspect startup/migration errors
```

For a clean demonstration database, `docker compose down --volumes` removes all local database data. Restart to recreate the schema and seeds.

## Run services locally

Prerequisites: .NET SDK 10, Node.js 24 LTS, npm, and SQL Server 2022+ (local, container, or remote).

### 1. Start SQL Server

```bash
cp .env.example .env
docker compose up -d sqlserver
```

Alternatively configure an existing SQL Server through the connection string below. SQL authentication must be enabled and the login must be able to create/migrate the development database.

### 2. Restore and migrate

```bash
dotnet restore TradeSphere.sln
dotnet tool restore
dotnet ef database update --project backend/TradeSphere.Api -- --environment Development
```

`appsettings.json` uses `localhost:1433`, database `TradeSphere`, login `sa`, and the example SQL password. If you changed `SQL_PASSWORD` for Compose, also set the local API connection string. On macOS/Linux:

```bash
export ConnectionStrings__DefaultConnection='Server=localhost,1433;Database=TradeSphere;User Id=sa;Password=YOUR_PASSWORD;TrustServerCertificate=True;Encrypt=True;Connect Timeout=5'
```

In PowerShell, use `$env:ConnectionStrings__DefaultConnection = '...'` instead. For a remote server, substitute its hostname/port and credentials. `TrustServerCertificate=True` is for local development certificates.

### 3. Start the C# API

```bash
dotnet run --project backend/TradeSphere.Api
```

The launch profile selects Development and port 5050. Development startup applies any pending migrations and seeds roles, categories, assets, and demo users. Seeding is idempotent: existing records are retained. `Database__Initialize=false` disables startup initialization after setup.

To initialize and seed without starting the HTTP server:

```bash
dotnet run --project backend/TradeSphere.Api -- --initialize-db
```

### 4. Start the frontend in a second terminal

```bash
cd frontend
cp .env.example .env.local
npm ci
npm run dev
```

Open **http://localhost:3000**. `API_PROXY_URL` is a private Next.js setting, defaulting to `http://localhost:5050`; the browser always talks to `/api` on its own frontend origin. Restart Next.js after changing it. In a production build, rewrite destinations are resolved at build time, so rebuild after changing the API origin. The Docker build sets it to `http://api:8080`.

## Configuration

ASP.NET Core supports environment variables using `__` for nested keys. Compose’s `.env` is consumed by Compose; it is not automatically loaded by `dotnet run`.

| Setting | Meaning |
| --- | --- |
| `ConnectionStrings__DefaultConnection` | SQL Server connection string |
| `Jwt__Key` | JWT signing secret, at least 32 characters |
| `Jwt__Issuer`, `Jwt__Audience` | Validated issuer/audience; defaults in appsettings |
| `Trading__StartingBalance` | Initial virtual USD, four decimal places, 0–1,000,000,000 |
| `Database__Initialize` | Apply migrations and seed at startup |
| `Seed__DemoUsers` | Create the two demo accounts if absent |
| `Seed__AdminPassword`, `Seed__UserPassword` | Required when creating demo users |
| `Cookies__Secure` | Force HTTPS-only session cookies behind an HTTPS proxy |
| `API_PROXY_URL` | Server-only frontend API origin |
| `MarketData__Enabled` | Enable external quotes/charts (default true) |
| `MarketData__TwelveDataApiKey` | Optional server-only stock/ETF data key |

The checked-in signing key and demo credentials are development examples. Outside Development, supply a random `Jwt__Key`, use HTTPS with secure cookies, and turn off demo user seeding. Swagger is enabled in Development. The API accepts JWT bearer authentication and issues browser sessions through HttpOnly, SameSite=Strict cookies. Failed logins lock an account for five minutes after five attempts; requests are rate-limited.

## Live market charts and paper trading

Open Markets and choose BTC, ETH, or SOL. Candlestick and line charts support 1D, 1W, 1M, and 1Y ranges, panning, zooming, and an average-purchase-price line. Quote polling is every 10 seconds for crypto, and candles refresh every 60 seconds. A worker refreshes stored crypto prices roughly every 20 seconds; market lists and portfolio views poll the backend every 20 seconds. Prices shown in those tables are the most recent stored snapshots, with retrieval times on the market list.

Kraken's public USD market-data endpoints work without an API key. Quotes use the last traded price, not a broker fill, spread, or order book. The retrieved time represents when TradeSphere received the response; Kraken's ticker response does not include the last trade's timestamp. Charts preserve the provider's UTC OHLC timestamps and include the currently forming candle. Quotes and charts are cached and shared across users.

**Stocks/ETFs require your own Twelve Data key and an appropriate data plan.** They remain clearly marked as manual paper trading until configured. Add the following to the root `.env` for Compose:

```dotenv
MARKET_DATA_ENABLED=true
TWELVE_DATA_API_KEY=your_key_here
```

Then restart the API:

```bash
docker compose up -d --force-recreate api
```

For native `dotnet run`, set `MarketData__TwelveDataApiKey` in the process environment or .NET user secrets. Never put this key in `NEXT_PUBLIC_*` variables. Provider HTTP request logging is disabled so the key is not written to request logs. Stock quotes cache for 60 seconds; a background worker rotates one stock per refresh cycle to reduce provider credit usage. Actual market-data latency, symbol access, and quotas depend on the provider plan. The UI displays the stock provider timestamp and market-open/closed flag where supplied. Outside market hours, paper execution can use the latest provider closing quote. Chart ranges for stocks end at the latest available provider candle so weekends still show the last session.

Connected orders obtain a quote before acquiring SQL locks, validate its provider, symbol, price, and retrieval age, and recheck it inside the serializable transaction. Crypto quotes older than 30 seconds and stock snapshots older than 90 seconds are rejected. The final execution price may change from the estimate in the review dialog. Provider failures leave wallet, holdings, and history unchanged. The trade confirmation toast reports the actual executed price and total.

To run entirely offline for a school demonstration, set `MARKET_DATA_ENABLED=false` in Compose (or `MarketData__Enabled=false` for native hosting). All assets then use explicit manual pricing and live charts are unavailable.

Provider references: [Kraken ticker](https://docs.kraken.com/api-reference/market-data/get-ticker-information), [Kraken OHLC](https://docs.kraken.com/api-reference/market-data/get-ohlc-data), [Twelve Data](https://twelvedata.com/docs), and [TradingView Lightweight Charts](https://tradingview.github.io/lightweight-charts/docs).

## Structure

```text
backend/
  TradeSphere.Api/
    Controllers/      REST endpoints and authorization
    Services/         Identity token creation, trade rules and atomic execution
    DTOs/             Request validation and response contracts
    Models/           Identity user and domain entities
    Data/             EF configuration and idempotent seed initialization
    Migrations/       Initial schema, live-price metadata migration and snapshot
  TradeSphere.Tests/  Unit, API authorization, and real SQL integration tests
frontend/
  app/                Public, authenticated, and admin routes
  components/         Dashboard, forms, tables, charts and accessible dialogs
  components/ui/      Adapted shadcn/ui Button/Dialog primitives
  lib/                Typed API client, resources, auth types and formatting
docs/
  er-diagram.md       Mermaid diagram including Identity relationships
  schema.sql          Generated idempotent SQL Server migration script
  openapi.json        Generated Swagger/OpenAPI snapshot
  api.md              Endpoint, authentication, precision and query guide
  assignment-brief.md Original Bulgarian assignment requirements
  assignments.md      Bulgarian analysis, evidence and defense walkthrough
```

## Business rules

- All funds and executions are simulated. Crypto prices use Kraken public market data; stocks/ETFs use Twelve Data when configured and otherwise stay explicitly labeled manual.
- Trades use a **server-obtained quote**, never a client-supplied price or total. For connected assets, expired or unavailable quotes reject the order with 503; no seed-price fallback is allowed.
- Money and execution prices use `decimal(19,4)`; quantities and weighted average purchase prices use `decimal(19,8)`. The API accepts decimal strings to preserve quantity input. Client totals are estimates.
- A trade’s total rounds to four decimals, away from zero. Trades whose rounded value is zero are rejected.
- Buys debit the wallet and update the weighted average cost. Sells credit the wallet and preserve the average cost of the remaining quantity. Fully sold positions are removed.
- Serializable SQL transactions enclose wallet, holding, and transaction writes. A failed operation rolls back all changes. Concurrent lock conflicts return 409 and require a deliberate retry.
- Portfolio value uses the latest stored prices, updated by the market worker and trade execution. Unrealized return compares value to remaining cost basis. Asset detail charts show real provider OHLC history; dashboard activity shows executed buy/sell volume.
- User ownership comes from the validated JWT subject. Users cannot request someone else’s wallet/history by supplying an ID.
- Categories containing assets and assets with financial history cannot be deleted. User deactivation preserves the audit trail.
- Server-side LINQ handles filtering, sorting, and paging. No frontend mock data is used.

## Verification

```bash
dotnet build TradeSphere.sln
dotnet test TradeSphere.sln
dotnet ef migrations has-pending-model-changes --project backend/TradeSphere.Api -- --environment Development
cd frontend
npm run typecheck
npm run build
```

The default test run includes decimal business rules and API authentication/validation tests. **Eleven SQL integration tests explicitly skip unless `TRADESPHERE_TEST_SQL` is supplied.** They create a unique database, apply real migrations and seeds, execute HTTP requests, and delete that test database afterwards. Use a development SQL Server login with create/drop database permission:

```bash
TRADESPHERE_TEST_SQL='Server=localhost,1433;User Id=sa;Password=TradeSphere_demo2026!;TrustServerCertificate=True;Encrypt=True' dotnet test TradeSphere.sln
```

PowerShell:

```powershell
$env:TRADESPHERE_TEST_SQL='Server=localhost,1433;User Id=sa;Password=TradeSphere_demo2026!;TrustServerCertificate=True;Encrypt=True'
dotnet test TradeSphere.sln
```

The eleven SQL integration tests check buy/sell round trips, rejection rollback, concurrent overspending prevention, account isolation, complete asset/category CRUD, input validation, SQL constraints, repeatable seeding, combined search/category/sort/pagination, role changes, session revocation, and logout. GitHub Actions runs it with an actual SQL Server service and also builds the frontend.

Verified on the build machine: the .NET and Next.js production builds, Docker Compose builds/startup, all 61 business/API/market-data/SQL integration tests with zero skips, matching EF migration/model, generated Swagger document, healthy SQL Server, and HTTP checks through the frontend for login, HttpOnly/SameSite cookies, account identity, assets, and portfolio reads. The browser automation host is unavailable, so visual layout and browser interaction checks remain unverified. See the [original assignment requirements](docs/assignment-brief.md), [Bulgarian assignment analysis and defense walkthrough](docs/assignments.md), [API guide](docs/api.md), and [ER diagram](docs/er-diagram.md).

Implementation references: [ASP.NET Core JWT validation](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/configure-jwt-bearer-authentication?view=aspnetcore-10.0) and [EF Core transactions](https://learn.microsoft.com/en-us/ef/core/saving/transactions).
