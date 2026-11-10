# Performance & Scalability Guide

Every optimisation in PizzaTracking, **why** it exists and **where** to find it.

| # | Technique | Where | Why it matters |
|---|---|---|---|
| 1 | **CQRS** (command / handler / validator in separate files) | `PizzaTracking.Application/Features/**` | Reads and writes are optimised differently: queries use `AsNoTracking` + projection + cache, commands use tracking + concurrency tokens. |
| 2 | **Result pattern** | `Domain/Common/Result.cs`, `WebAPI/Controllers/ApiControllerBase.cs` | Expected failures are values, not exceptions (exceptions are expensive and hide control flow). One place maps `ErrorType` → HTTP status. |
| 3 | **Pagination** with server-side max page size (50) | `Application/Common/Models/PageRequest.cs`, `QueryableExtensions.ToPagedResultAsync` | A client can never download the whole table. Deterministic `ORDER BY` before `Skip/Take`. |
| 4 | **HybridCache** (L1 memory + L2 Redis) with tags & stampede protection | `Infrastructure/Caching/HybridCacheService.cs` | Menu/categories/autocomplete/driver→delivery lookups are served from memory. 1,000 concurrent misses = 1 SQL query. Tag invalidation after admin edits (`CacheInvalidationBehavior`). |
| 5 | **Redis** for live driver location | `Infrastructure/Caching/DistributedDriverLocationStore.cs` | GPS pings every 5 s never hit SQL; a throttled copy is persisted every 30 s in a background job. |
| 6 | **Database indexes** | `Infrastructure/Persistence/Configurations/*`, migration `PerformanceIndexesAndFixes` | Covering index for the menu (`INCLUDE Price, ImageUrl, CategoryId`), `(CategoryId, IsAvailable)`, `(CustomerId, CreatedAt)`, `(Status, CreatedAt)`, unique `OrderNumber`, unique `RefreshTokens.TokenHash`, filtered unique "one active delivery per driver". |
| 7 | **Select only needed columns** | every query handler (`.Select(x => new Dto(...))`) | Less I/O, less memory, enables covering indexes, no change tracker. |
| 8 | **N+1 fixed** | `GetAdminOrdersQueryHandler`, `GetDriversQueryHandler`, `GetMyDeliveriesQueryHandler`, `IIdentityService.GetDisplayNamesAsync` | Names are resolved with ONE batched `WHERE Id IN (...)`; counts/exists are SQL sub-queries; collections projected in the same statement. |
| 9 | **Bulk updates/deletes** | `ExecuteUpdateAsync` / `ExecuteDeleteAsync` in cart, logout, refresh-token reuse, geocoding | One SQL statement, no SELECT + tracking + UPDATE. |
| 10 | **Connection pooling** | `Infrastructure/DependencyInjection.cs` (`Min/Max Pool Size`) | TCP/login handshake reused. |
| 11 | **DbContext pooling** | `AddPooledDbContextFactory<AppDbContext>(poolSize: 256)` | DbContext objects are reset and reused instead of allocated per request. |
| 12 | **Parallel independent requests** | `GetOrderByIdQueryHandler`, `GetOrderDriverLocationQueryHandler` (`Task.WhenAll` SQL + Redis); frontend `Promise.all` in `app/page.tsx` | Latency = max(a, b) instead of a + b. |
| 13 | **Background job queue** for slow work | `Infrastructure/BackgroundJobs/*` | Image optimisation, geocoding (external API), throttled location persistence never block an HTTP request. |
| 14 | **Timeouts on external APIs** | `AddStandardResilienceHandler` in `Infrastructure/DependencyInjection.cs`, `Geocoding` config | 3 s per attempt, 8 s total, retry + circuit breaker → a slow provider cannot exhaust our threads. Frontend fetches also have timeouts (`lib/api.ts`). |
| 15 | **Response compression** (Brotli + Gzip) | `AddCompression()` + nginx `gzip` | JSON shrinks 70-90 %. |
| 16 | **WebP images** (+ AVIF via Next.js) | `Infrastructure/Images/SkiaImageService.cs` (SkiaSharp), `frontend/next.config.mjs` | Uploaded photos → resized WebP (400/800 px), metadata stripped; Next.js serves AVIF/WebP by `Accept` header. |
| 17 | **CDN** | `Storage:CdnBaseUrl`, `AssetUrlResolver`, Next.js `assetPrefix`, immutable `Cache-Control` | Versioned file names → cache forever at the edge; switching CDN is a config change. |
| 18 | **Lazy loading** | `next/image` (lazy by default), `next/dynamic` for the Leaflet map | Off-screen images and the map library (~150 KB) are downloaded only when needed. |
| 19 | **SSR** | `frontend/app/page.tsx` (server component) | HTML arrives with the menu already rendered → fast first paint & SEO. |
| 20 | **Skeleton loading** | `frontend/components/Skeleton.tsx`, `app/loading.tsx` | Instant visual feedback, no layout shift. |
| 21 | **Debounced autocomplete** | `frontend/hooks/useDebounce.ts`, `components/SearchBox.tsx` | 300 ms debounce + `AbortController` + memo cache → 1 request instead of 10 while typing; `StartsWith` → index seek. |
| 22 | **No duplicate API calls** | `frontend/lib/api.ts` (in-flight GET de-duplication), SWR dedupe, disabled buttons while submitting | Same request at the same time = one network call. |
| 23 | **No unnecessary re-renders** | `memo` (`OrderTimeline`, `CartRow`, `AddToCartButton`), `useCallback`, SignalR handlers kept in a ref | GPS updates every 5 s only re-render the map marker. |
| 24 | **Load balancing over several instances** | `docker-compose.yml` (`replicas: 3`), `deploy/nginx/nginx.conf` (`least_conn`) | Stateless API + Redis (cache + SignalR backplane) → scale with `docker compose up --scale api=N`. |
| 25 | **Edge micro-cache** | nginx `proxy_cache` (10 s + `proxy_cache_lock`) | Traffic spikes on the menu hit nginx, not .NET. |
| 26 | **OpenTelemetry** | `WebAPI/Extensions/ApiServiceCollectionExtensions.cs` (`AddObservability`), `TelemetryBehavior`, `SlowRequestMiddleware` | Traces HTTP → handler → SQL → Redis/HTTP. Slow requests are tagged `http.slow=true` / `pizzatracking.slow=true`, counted, logged and visible in Jaeger (`http://localhost:16686`). `Server-Timing` header in DevTools. |
| 27 | **Rate limiting** | `AddRateLimits()` | Protects login (brute force), GPS endpoint (per driver) and search. |
| 28 | **Runtime tuning** | `PizzaTracking.WebAPI.csproj` | Server GC, Tiered PGO. |

## How to find slow endpoints

1. `docker compose up -d --build`
2. Open Jaeger → service `PizzaTracking.API` → tag filter `http.slow=true` (HTTP) or `pizzatracking.slow=true` (MediatR handler).
3. The span tree shows exactly which SQL statement / Redis call / external API took the time.
4. Metrics `pizzatracking.http.slow_requests` and `pizzatracking.request.duration` can be scraped into Prometheus/Grafana for alerting.
