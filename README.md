# 🍕 PizzaTracking

Order pizza online and **track it live** – from the oven to the door.
ASP.NET Core 9 · Clean Architecture · CQRS + MediatR · Result pattern · EF Core + SQL Server · Redis (HybridCache + SignalR backplane) · SignalR · JWT · OpenTelemetry · Next.js (SSR) · Docker · nginx load balancer · GitHub Actions.

> Full technical design: [`docs/PIZZA_ORDER_TRACKING_DOCUMENTATION.md`](docs/PIZZA_ORDER_TRACKING_DOCUMENTATION.md)
> Every performance technique and where it lives: [`docs/PERFORMANCE.md`](docs/PERFORMANCE.md)
> Connecting a frontend to the API (every endpoint + JSON + SignalR): [`docs/FRONTEND_API_GUIDE.md`](docs/FRONTEND_API_GUIDE.md)

---

## Architecture

```text
Browser (Next.js SSR)            Driver app            Admin dashboard
        │  HTTPS + WSS (SignalR)      │                      │
        └──────────────┬──────────────┴──────────────────────┘
                       ▼
             nginx (load balancer, gzip, edge cache, /images)
                ┌──────┼──────┐
                ▼      ▼      ▼
             API #1  API #2  API #3     (stateless ASP.NET Core, scale with --scale api=N)
                └──────┼──────┘
          ┌────────────┼──────────────┐
          ▼            ▼              ▼
     SQL Server     Redis           Jaeger
   (source of     (HybridCache L2,  (OpenTelemetry
     truth)       driver location,   traces/metrics)
                  SignalR backplane)
```

```text
PizzaTracking.Domain          Entities, state machines (Order/Delivery), Result + Error   (no dependencies)
PizzaTracking.Application     CQRS: Features/<Area>/{Commands|Queries}/<UseCase>/
                              ├─ XxxCommand.cs            (request)
                              ├─ XxxCommandHandler.cs     (one use case)
                              └─ XxxCommandValidator.cs   (FluentValidation)
                              Common/Behaviors: Telemetry → Validation → CacheInvalidation → Handler
PizzaTracking.Infrastructure  EF Core (pooled), migrations, Identity/JWT, HybridCache/Redis,
                              background jobs, geocoding (timeouts), image optimisation (WebP)
PizzaTracking.WebAPI          Thin controllers (ISender), SignalR hub, middleware, OpenTelemetry
frontend/                     Next.js 15 (App Router, SSR, skeletons, debounced search, lazy map) → see frontend/README.md
tests/                        xUnit unit tests (domain rules, validation pipeline)
deploy/nginx/                 Load balancer config
```

### Request flow

`Controller → ISender → TelemetryBehavior (span + slow detection) → ValidationBehavior → CacheInvalidationBehavior → Handler → Domain rules → EF Core / Redis → Result → ProblemDetails / JSON`

After a successful commit the handler calls `IRealtimeNotifier` → SignalR → Redis backplane → every instance → the customer's browser.

---

## Quick start

### Option A – everything in Docker (recommended)

```bash
cp .env.example .env          # set SA_PASSWORD, JWT_KEY, ADMIN_PASSWORD
docker compose up -d --build
```

| URL | What |
|---|---|
| http://localhost | Web app (Next.js through nginx) |
| http://localhost/swagger | API docs |
| http://localhost/health/ready | Readiness (SQL + Redis) |
| http://localhost:16686 | Jaeger – OpenTelemetry traces (filter `http.slow=true`) |

Scale the API: `docker compose up -d --scale api=5` (nginx balances with `least_conn`).

### Option B – local development

Requirements: .NET 9 SDK, SQL Server (LocalDB/Express/Docker), Node 22. Redis is optional (falls back to in-memory).

```bash
# API  (Development settings migrate + seed automatically; admin: admin@pizzatracking.local / Admin12345)
dotnet run --project PizzaTracking.WebAPI          # http://localhost:5229/swagger

# Frontend
cd frontend && cp .env.example .env.local && npm ci && npm run dev   # http://localhost:3000
```

Optional Redis: `docker run -d -p 6379:6379 redis:7-alpine` and set `ConnectionStrings:Redis=localhost:6379`.

### Migrations

```bash
dotnet ef migrations add <Name> -p PizzaTracking.Infrastructure -s PizzaTracking.WebAPI -o Persistence/Migrations
dotnet ef database update      -p PizzaTracking.Infrastructure -s PizzaTracking.WebAPI
```

CI runs `dotnet ef migrations has-pending-model-changes` so the model and migrations never drift.

### Tests

```bash
dotnet test PizzaTracking.slnx
```

---

## API overview

| Area | Endpoints |
|---|---|
| Auth | `POST /api/auth/register` · `login` · `refresh-token` · `logout` |
| Menu | `GET /api/pizzas?search=&categoryId=&pageNumber=&pageSize=` · `GET /api/pizzas/{id}` · `GET /api/pizzas/suggestions?term=` · `GET /api/categories` |
| Menu admin | `POST/PUT/DELETE /api/pizzas` · `POST /api/pizzas/{id}/image` (→ WebP in background) · `POST/PUT/DELETE /api/categories` |
| Cart | `GET /api/cart` · `POST /api/cart/items` · `PUT/DELETE /api/cart/items/{id}` · `DELETE /api/cart` |
| Orders | `POST /api/orders` · `GET /api/orders` · `GET /api/orders/active` · `GET /api/orders/{id}` · `POST /api/orders/{id}/cancel` · `GET /api/orders/{id}/driver-location` |
| Admin | `GET /api/admin/orders?status=Pending,Ready` · `PUT /api/admin/orders/{id}/status` · `POST /api/admin/orders/{id}/assign-driver` · `GET/POST /api/admin/drivers` · `GET /api/admin/dashboard` |
| Driver | `GET /api/driver/orders` · `POST /api/driver/orders/{id}/accept` · `/start` · `/complete` · `POST /api/driver/location` |

Errors use RFC 7807 `ProblemDetails` with `code`, `traceId` and (for validation) `errors`.

### SignalR – `/hubs/order-tracking`

- Auth: JWT in `?access_token=` (WebSockets only, `skipNegotiation: true` → no sticky sessions needed).
- Client → server: `JoinOrderGroup(orderId)` (ownership checked server-side), `LeaveOrderGroup(orderId)`.
- Server → client: `OrderCreated` (admins), `OrderStatusChanged`, `DriverAssigned`, `DriverLocationUpdated`.

---

## Performance highlights

CQRS · Result pattern · pagination (max 50) · HybridCache (memory + Redis, stampede protection, tag invalidation) · covering/composite indexes · projection to DTOs only · N+1 removed (batched lookups, sub-queries) · bulk `ExecuteUpdate/Delete` · SQL connection pooling + DbContext pooling · parallel independent reads · background job queue for slow work · timeouts + retry + circuit breaker on external APIs · Brotli/Gzip · WebP (AVIF via Next.js) · CDN-ready immutable assets · lazy loading · SSR · skeleton loading · debounced autocomplete · request de-duplication · memoised components · nginx load balancer over N instances + edge micro-cache · OpenTelemetry slow-request tracking.

Details and file locations: [`docs/PERFORMANCE.md`](docs/PERFORMANCE.md).

---

## Configuration

| Key | Description |
|---|---|
| `ConnectionStrings:DefaultConnection` | SQL Server (pool size defaults: min 5 / max 200) |
| `ConnectionStrings:Redis` | Redis; empty → in-memory cache (single instance only) |
| `Jwt:Key` | ≥ 32 chars, **from env/secrets only** (`Jwt__Key`) |
| `Database:MigrateOnStartup` / `SeedOnStartup` | Apply migrations / seed roles, admin, demo menu |
| `Storage:CdnBaseUrl` | Public CDN host for images |
| `Geocoding:*` | Nominatim URL and timeouts |
| `Performance:SlowRequestThresholdMs` | Slow request threshold (default 500 ms) |
| `OTEL_EXPORTER_OTLP_ENDPOINT` | Enables OpenTelemetry export (Jaeger / Grafana / Aspire) |

---

## 🇪🇬 ملخص بالعربي

- **CQRS**: كل use case في فولدر لوحده: `Command` في ملف و `Handler` في ملف و `Validator` في ملف.
- **Result pattern**: مفيش exceptions للأخطاء المتوقعة، والـ API بيرجع `ProblemDetails` موحد.
- **الأداء**: Pagination، Cache (Memory + Redis)، Indexes، Select للأعمدة المطلوبة بس، حل N+1، Connection/DbContext pooling، طلبات متوازية، Background jobs للمهام البطيئة، Timeout للـ external APIs، Gzip/Brotli، WebP/AVIF، CDN، Lazy loading، SSR، Skeleton loading، Debounce للبحث، منع تكرار الطلبات، منع الـ re-render الغير ضروري، و Load balancer على 3 instances.
- **المراقبة**: OpenTelemetry + Jaeger لتتبع الـ APIs البطيئة (`http.slow=true`).
- التشغيل: `docker compose up -d --build` وبعدين افتح `http://localhost`.

---

Made by **Ahmed03555**.
