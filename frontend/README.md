# 🍕 PizzaTracking – Frontend

The web app for PizzaTracking, built with **Next.js 15 (App Router) + React 19 + TypeScript**.
Customers browse the menu, add pizzas to the cart, place an order and **track it live** on a map.

> Backend, API and architecture: see the [main README](../README.md).
> Performance techniques across the whole system: [`docs/PERFORMANCE.md`](../docs/PERFORMANCE.md).
> **Every endpoint with request/response JSON + SignalR events: [`docs/FRONTEND_API_GUIDE.md`](../docs/FRONTEND_API_GUIDE.md)**

---

## Pages

| Route | File | Rendering | What it does |
|---|---|---|---|
| `/` | `app/page.tsx` | **SSR** (server component) | Menu: categories, search, paged pizza grid |
| `/cart` | `app/cart/page.tsx` | Client | Cart lines, quantities, place order |
| `/orders/[id]` | `app/orders/[id]/page.tsx` + `TrackingView.tsx` | Client + SignalR | Live status timeline, driver, map |
| `/login` | `app/login/page.tsx` | Client | Login, stores the session |

Loading and error states: `app/loading.tsx` (skeleton) and `app/error.tsx` (retry).

---

## Folder structure

```text
frontend/
├─ app/                     # Routes (App Router)
│  ├─ layout.tsx            # Header, fonts, preconnect to the API
│  ├─ page.tsx              # SSR menu
│  ├─ loading.tsx           # Skeleton shown while the menu renders
│  ├─ error.tsx
│  ├─ globals.css           # Plain CSS (no CSS-in-JS runtime)
│  ├─ cart/page.tsx
│  ├─ login/page.tsx
│  └─ orders/[id]/          # page.tsx (server wrapper) + TrackingView.tsx (live)
├─ components/
│  ├─ PizzaCard.tsx         # Server component + next/image
│  ├─ AddToCartButton.tsx   # Small client island
│  ├─ SearchBox.tsx         # Debounced autocomplete
│  ├─ CategoryTabs.tsx
│  ├─ OrderTimeline.tsx     # memo
│  ├─ DriverMap.tsx         # Leaflet, loaded lazily
│  ├─ Skeleton.tsx          # All skeleton placeholders
│  └─ Header.tsx
├─ hooks/
│  ├─ useDebounce.ts
│  └─ useOrderTracking.ts   # SignalR connection
├─ lib/
│  ├─ api.ts                # The ONLY place that calls fetch
│  ├─ auth.ts               # Session in localStorage
│  └─ types.ts              # API response types
├─ next.config.mjs
├─ Dockerfile
└─ .env.example
```

---

## Getting started

Requirements: **Node 22** and the API running (see the main README).

```bash
cd frontend
cp .env.example .env.local
npm ci
npm run dev          # http://localhost:3000
```

| Script | Description |
|---|---|
| `npm run dev` | Development server with hot reload |
| `npm run build` | Production build (also type-checks) |
| `npm start` | Run the production build |
| `npm run typecheck` | TypeScript only |

### Environment variables

| Variable | Used by | Example | Description |
|---|---|---|---|
| `NEXT_PUBLIC_API_URL` | Browser + build | `http://localhost:5229` | Public API URL (through nginx in Docker: `http://localhost`) |
| `API_INTERNAL_URL` | Server (SSR) | `http://nginx` | Container-to-container URL for server rendering. Falls back to `NEXT_PUBLIC_API_URL` |
| `NEXT_PUBLIC_CDN_URL` | Build | `https://cdn.example.com` | Serves JS/CSS chunks from a CDN (`assetPrefix`) |
| `NEXT_PUBLIC_IMAGES_CDN_URL` | Build | `https://img.example.com` | Allows pizza images from a CDN host |

`NEXT_PUBLIC_*` values are baked into the bundle at **build time**. Rebuild after changing them.

---

## How it talks to the backend

### REST: `lib/api.ts`

Every request goes through one `api<T>()` function, so fetch code is never copied around:

- **Timeout** on every call (`AbortSignal.timeout`, 8 s by default), so a slow API never freezes the UI.
- **Duplicate GETs** that are already in flight share one promise, so only one network call is made.
- Adds `Authorization: Bearer …` automatically.
- Errors are thrown as `ApiError`, which carries the API's `ProblemDetails` (`status`, `title`, `code`, `errors`).
- On the server it can use the Next.js data cache (`revalidate`, `tags`).

```ts
const pizzas = await api<PagedResult<Pizza>>('/api/pizzas?pageNumber=1', { auth: false, revalidate: 60 });
await api('/api/cart/items', { method: 'POST', body: { pizzaId, quantity: 1 } });
```

Client components use **SWR** (`swrFetcher`). It caches responses, deduplicates requests and revalidates in the background.

### Real time: `hooks/useOrderTracking.ts`

- Connects to `/hubs/order-tracking` with the JWT and calls `JoinOrderGroup(orderId)`.
- Uses **WebSockets only** (`skipNegotiation`), so no sticky sessions are needed behind the load balancer.
- Listens for `OrderStatusChanged`, `DriverLocationUpdated` and `DriverAssigned`.
- Reconnects automatically and **re-fetches** the order after reconnecting, to catch events missed while offline.
- No polling.

---

## Performance features

| Feature | Where | Effect |
|---|---|---|
| **SSR** | `app/page.tsx` | HTML arrives with the menu already in it, so first paint is fast and the page is SEO friendly |
| **Parallel requests** | `Promise.all` in `app/page.tsx` | Categories and pizzas load at the same time |
| **Skeleton loading** | `components/Skeleton.tsx`, `app/loading.tsx` | Instant feedback and no layout shift (CLS) |
| **Debounced autocomplete** | `hooks/useDebounce.ts`, `components/SearchBox.tsx` | Waits 300 ms after typing stops, aborts stale requests and caches previous terms, so typing one name sends 1 request instead of 10 |
| **AVIF / WebP** | `next.config.mjs` (`images.formats`) | The browser gets the smallest format it supports |
| **Lazy loading** | `next/image` (lazy by default), `next/dynamic` for `DriverMap` | Off-screen images and Leaflet (~150 KB) load only when needed |
| **Eager LCP image** | `priority` on the first row of cards | The largest visible image loads first |
| **No unnecessary re-renders** | `memo` (`OrderTimeline`, `CartRow`, `AddToCartButton`), `useCallback`, SignalR handlers stored in a ref | A GPS update every 5 s only moves the map marker |
| **Less JavaScript** | Server components (`PizzaCard`, `CategoryTabs`); only buttons and search are client components | Smaller bundle |
| **No duplicate submits** | Buttons are disabled while a request is running | No double orders |
| **CDN ready** | `assetPrefix`, `Cache-Control: immutable` on `/_next/static` | Hashed assets are cached forever |
| **Plain CSS** | `app/globals.css` | No CSS-in-JS runtime cost; respects `prefers-reduced-motion` |

---

## Docker

```bash
docker build -t pizzatracking-web \
  --build-arg NEXT_PUBLIC_API_URL=http://localhost \
  frontend
docker run -p 3000:3000 -e API_INTERNAL_URL=http://host.docker.internal:5229 pizzatracking-web
```

The image uses Next.js `output: 'standalone'` (a small, self-contained Node server) and runs as the non-root `node` user.
In `docker-compose.yml` this app runs as the `web` service behind nginx.

---

## Adding a new page

1. Create `app/<route>/page.tsx`. Keep it a **server component** unless it needs state, effects or browser APIs.
2. Fetch data with `api<T>()` from `lib/api.ts`. Never call `fetch` directly.
3. Add the response type to `lib/types.ts`.
4. Add a `loading.tsx` that uses the skeletons from `components/Skeleton.tsx`.
5. Move interactive parts into small `'use client'` components, and wrap them in `memo` if they re-render often.

---

Made by **Ahmed03555**.
