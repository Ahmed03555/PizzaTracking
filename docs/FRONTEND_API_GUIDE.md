# PizzaTracking – Frontend API Integration Guide

Everything a frontend (web / mobile / driver app) needs to connect to the backend:
base URL, authentication, every endpoint with request and response examples, errors, pagination, and real-time events.

> Swagger (always up to date): `http://localhost:5229/swagger` locally or `http://localhost/swagger` in Docker.

---

## 1. Basics

| Item | Value |
|---|---|
| Base URL (local) | `http://localhost:5229` |
| Base URL (Docker / nginx) | `http://localhost` |
| Format | JSON, **camelCase** |
| Enums | Sent and received as **strings** (`"Pending"`, `"OutForDelivery"`) |
| Dates | ISO 8601, **UTC** (`"2026-11-10T12:00:00Z"`) |
| IDs | GUID strings |
| Money | number with 2 decimals (`8.5`) |
| Auth header | `Authorization: Bearer <accessToken>` |

### Response status codes

| Code | Meaning | What the UI should do |
|---|---|---|
| `200` | OK with body | Use the data |
| `201` | Created | Body = new id or object |
| `202` | Accepted (processing in background) | Show "processing…" |
| `204` | Success, no body | Don't call `response.json()` |
| `400` | Validation error | Show `errors` next to the form fields |
| `401` | Not logged in / token expired | Refresh the token, then retry once; otherwise go to login |
| `403` | Logged in but wrong role | Show "not allowed" |
| `404` | Not found (also returned for *someone else's* order) | Show "not found" |
| `409` | Business rule / conflict (e.g. wrong order status, someone else edited first) | Show `title`, then re-fetch |
| `429` | Too many requests | Wait, then retry |
| `500` | Server error | Generic message + `traceId` |

### Error body (ProblemDetails)

Every error has the same shape:

```json
{
  "type": "https://httpstatuses.io/409",
  "title": "Only pending orders can be cancelled.",
  "status": 409,
  "instance": "/api/orders/7f1c.../cancel",
  "code": "Order.CannotCancel",
  "traceId": "4bf92f3577b34da6a3ce929d0e0e4736"
}
```

Validation (`400`) also includes `errors`, keyed by field name:

```json
{
  "title": "One or more validation errors occurred.",
  "status": 400,
  "code": "DeliveryAddress",
  "errors": {
    "DeliveryAddress": ["'Delivery Address' must not be empty."],
    "Latitude": ["'Latitude' must be between -90 and 90."]
  },
  "traceId": "..."
}
```

> Branch on `code` in the UI, not on `title`. The title text can change; the code is stable.

### Paged responses

Every list that can grow is paged. Send `pageNumber` (from 1) and `pageSize` (max **50**, default 20).

```json
{
  "items": [ ... ],
  "pageNumber": 1,
  "pageSize": 20,
  "totalCount": 57,
  "totalPages": 3,
  "hasPreviousPage": false,
  "hasNextPage": true
}
```

---

## 2. Authentication

### Flow

1. `POST /api/auth/login` (or `register`) → store `accessToken` + `refreshToken`.
2. Send `Authorization: Bearer <accessToken>` on every protected call.
3. The access token lives **15 minutes**. When a call returns `401` (or just before `accessTokenExpiresAt`), call `POST /api/auth/refresh-token`.
4. Refresh returns a **new pair**. The old refresh token stops working (rotation). **Replace both tokens.**
5. If refresh returns `401`, the session is over → go to login.
6. Logout → `POST /api/auth/logout` with the refresh token, then clear local storage.

> Run only **one** refresh at a time. If several requests get `401` together, let them wait for the same refresh promise. Reusing an old refresh token is treated as theft and logs the user out everywhere.

Roles come in `roles`: `"Customer"`, `"Admin"`, `"Driver"`. Use them to choose which screens to show.

### `POST /api/auth/register` (public, customers only)

```json
// request
{ "email": "ahmed@mail.com", "password": "Pizza1234", "fullName": "Ahmed Yasser", "phoneNumber": "+201001234567" }
```

Password rules: at least 8 characters, with an uppercase letter, a lowercase letter and a digit.

```json
// 200 response (same shape for login and refresh)
{
  "userId": "0b5c...e1",
  "email": "ahmed@mail.com",
  "displayName": "Ahmed Yasser",
  "roles": ["Customer"],
  "accessToken": "eyJhbGciOi...",
  "accessTokenExpiresAt": "2026-11-10T12:15:00Z",
  "refreshToken": "q8Zk...==",
  "refreshTokenExpiresAt": "2026-11-24T12:00:00Z"
}
```

Errors: `400` validation, `409` `Auth.EmailTaken`.

### `POST /api/auth/login` (public)

```json
{ "email": "ahmed@mail.com", "password": "Pizza1234" }
```

Response: same as register. Errors: `401` `Auth.InvalidCredentials`, `403` `Auth.LockedOut` (5 wrong passwords → locked for 15 min).

### `POST /api/auth/refresh-token` (public)

```json
{ "refreshToken": "q8Zk...==" }
```

Response: a new token pair. Error: `401` `Auth.InvalidRefreshToken`.

### `POST /api/auth/logout` (logged in) → `204`

```json
{ "refreshToken": "q8Zk...==" }
```

> Auth endpoints are limited to **10 requests per minute per IP** (`429` after that).

---

## 3. Menu (public, no token)

### `GET /api/categories`

```json
[
  { "id": "c1...", "name": "Classic", "description": "Timeless favourites", "pizzaCount": 3 },
  { "id": "c2...", "name": "Spicy", "description": "For the brave", "pizzaCount": 2 }
]
```

### `GET /api/pizzas?search=&categoryId=&pageNumber=1&pageSize=12`

All query parameters are optional. Only available pizzas are returned.

```json
{
  "items": [
    {
      "id": "p1...",
      "name": "Margherita",
      "description": "Tomato, mozzarella, basil",
      "price": 8.0,
      "imageUrl": "http://localhost/images/pizzas/p1-18f3a-800.webp",
      "isAvailable": true,
      "categoryId": "c1...",
      "categoryName": "Classic"
    }
  ],
  "pageNumber": 1, "pageSize": 12, "totalCount": 7, "totalPages": 1,
  "hasPreviousPage": false, "hasNextPage": false
}
```

`imageUrl` is already a full URL (CDN when configured) or `null`. Show a placeholder when it is `null`.

### `GET /api/pizzas/{id}`

Returns one pizza (same object as above). `404` `Pizza.NotFound`.

### `GET /api/pizzas/suggestions?term=mar&limit=8` (autocomplete)

```json
[ { "id": "p1...", "name": "Margherita" } ]
```

- `term`: 2–50 characters (`400` otherwise). `limit`: 1–20.
- **Debounce the input (300 ms)** and abort the previous request. Limited to 60 requests per minute per IP.

> Menu responses are cached for 60 s (`Cache-Control`). After an admin edits the menu, changes appear within about a minute.

---

## 4. Cart (role: Customer)

### `GET /api/cart`

```json
{
  "items": [
    {
      "id": "ci1...",
      "pizzaId": "p1...",
      "pizzaName": "Margherita",
      "imageUrl": null,
      "unitPrice": 8.0,
      "quantity": 2,
      "lineTotal": 16.0,
      "isAvailable": true
    }
  ],
  "total": 16.0,
  "itemCount": 2
}
```

Prices are always the **current** prices from the server. Never calculate totals for checkout on the client.

### `POST /api/cart/items` → `200` (body = cart item id)

```json
{ "pizzaId": "p1...", "quantity": 1 }
```

Adding the same pizza again increases its quantity (max 20 per line). `409` `Pizza.NotAvailable`.

### `PUT /api/cart/items/{itemId}` → `204`

```json
{ "quantity": 3 }
```

### `DELETE /api/cart/items/{itemId}` → `204`
### `DELETE /api/cart` (clear the cart) → `204`

---

## 5. Orders (customer side)

### `POST /api/orders` (role: Customer) → `201`

Creates the order from the **current cart** and empties the cart. Payment is cash on delivery.

```json
// request – send ONLY delivery info (no prices, no items)
{
  "deliveryAddress": "12 Tahrir St, Cairo",
  "latitude": 30.0444,
  "longitude": 31.2357,
  "notes": "Ring twice"
}
```

`latitude` and `longitude` are optional, but if you send one you must send both. Without them, the server looks up the address in the background.

```json
// 201 response
{ "orderId": "o1...", "orderNumber": "PZ-261110-7KQ2XA", "totalAmount": 16.0 }
```

Then navigate to `/orders/{orderId}` (tracking page). Errors: `409` `Order.CartEmpty`, `409` `Pizza.NotAvailable`, `400` validation.

> Disable the "Place order" button while the request is running, so the user can't create a duplicate order.

### `GET /api/orders?status=&pageNumber=&pageSize=` (role: Customer) – order history

```json
{
  "items": [
    {
      "id": "o1...",
      "orderNumber": "PZ-261110-7KQ2XA",
      "status": "Preparing",
      "totalAmount": 16.0,
      "createdAt": "2026-11-10T12:00:00Z",
      "itemCount": 1
    }
  ],
  "pageNumber": 1, "pageSize": 20, "totalCount": 1, "totalPages": 1,
  "hasPreviousPage": false, "hasNextPage": false
}
```

### `GET /api/orders/active` (role: Customer)

Returns the latest order that is not finished (same object as a history item). Use it for a "Track your order" banner. `404` `Order.NoActive` means there is no active order (hide the banner).

### `GET /api/orders/{id}` (owner customer, assigned driver, or admin) – tracking page

```json
{
  "id": "o1...",
  "orderNumber": "PZ-261110-7KQ2XA",
  "status": "OutForDelivery",
  "totalAmount": 16.0,
  "deliveryAddress": "12 Tahrir St, Cairo",
  "deliveryLatitude": 30.0444,
  "deliveryLongitude": 31.2357,
  "notes": "Ring twice",
  "cancelledReason": null,
  "timeline": {
    "createdAt": "2026-11-10T12:00:00Z",
    "confirmedAt": "2026-11-10T12:02:00Z",
    "preparingAt": "2026-11-10T12:05:00Z",
    "readyAt": "2026-11-10T12:20:00Z",
    "outForDeliveryAt": "2026-11-10T12:25:00Z",
    "deliveredAt": null,
    "cancelledAt": null
  },
  "items": [
    { "pizzaId": "p1...", "pizzaName": "Margherita", "unitPrice": 8.0, "quantity": 2, "lineTotal": 16.0 }
  ],
  "driver": { "driverId": "d1...", "name": "Mohamed", "deliveryStatus": "InTransit" },
  "driverLocation": { "latitude": 30.05, "longitude": 31.24, "recordedAt": "2026-11-10T12:30:05Z" }
}
```

- `driver` is `null` until a driver is assigned.
- `driverLocation` is only present while `status` is `"OutForDelivery"`. Show the map only then.
- `404` also means "this is not your order".

### `POST /api/orders/{id}/cancel` (role: Customer) → `204`

```json
{ "reason": "Changed my mind" }   // body is optional
```

Only works while the order is `Pending`. Otherwise `409` `Order.CannotCancel`.

### `GET /api/orders/{id}/driver-location`

```json
{ "latitude": 30.05, "longitude": 31.24, "recordedAt": "2026-11-10T12:30:05Z" }
```

Use it for the first map render or after a reconnect. Live updates arrive through SignalR (section 8).
Returns `404` `Delivery.LocationUnavailable` before the order is out for delivery.

---

## 6. Admin (role: Admin)

### `GET /api/admin/dashboard`

```json
{
  "todayByStatus": {
    "Pending": 3, "Confirmed": 1, "Preparing": 2, "Ready": 1,
    "OutForDelivery": 2, "Delivered": 14, "Cancelled": 1
  },
  "todayRevenue": 412.5,
  "availableDrivers": 4
}
```

### `GET /api/admin/orders?status=Pending,Ready&fromDate=2026-11-10&toDate=2026-11-10&search=PZ-2611&pageNumber=1&pageSize=20`

- `status`: comma-separated list (optional).
- `fromDate` / `toDate`: dates (the end date includes the whole day).
- `search`: start of an order number.

```json
{
  "items": [
    {
      "id": "o1...",
      "orderNumber": "PZ-261110-7KQ2XA",
      "status": "Pending",
      "totalAmount": 16.0,
      "createdAt": "2026-11-10T12:00:00Z",
      "itemCount": 1,
      "customerId": "u1...",
      "customerName": "Ahmed Yasser",
      "deliveryAddress": "12 Tahrir St, Cairo"
    }
  ],
  "pageNumber": 1, "pageSize": 20, "totalCount": 1, "totalPages": 1,
  "hasPreviousPage": false, "hasNextPage": false
}
```

### `GET /api/admin/orders/{id}`

Same as `GET /api/orders/{id}`.

### `PUT /api/admin/orders/{id}/status` → `204`

```json
{ "status": "Confirmed", "reason": null }
```

| Current status | Admin can set |
|---|---|
| `Pending` | `Confirmed`, or `Cancelled` (**reason required**) |
| `Confirmed` | `Preparing`, or `Cancelled` (**reason required**) |
| `Preparing` | `Ready` |
| `Ready` | → assign a driver (next endpoint) |

`OutForDelivery` and `Delivered` are set by the driver app only. Errors: `409` `Order.InvalidTransition`, `409` `Order.Concurrency` (someone else changed the order → re-fetch).

### `POST /api/admin/orders/{id}/assign-driver` → `204`

```json
{ "driverId": "d1..." }
```

The order must be `Ready`. Errors: `409` `Order.NotReady`, `409` `Order.AlreadyAssigned`, `409` `Driver.NotAvailable`.

### `GET /api/admin/drivers?onlyAvailable=true`

```json
[
  {
    "id": "d1...",
    "userId": "u9...",
    "name": "Mohamed",
    "vehicleInfo": "Scooter 123",
    "isAvailable": true,
    "isActive": true,
    "hasActiveDelivery": false
  }
]
```

### `POST /api/admin/drivers` → `201` (body = driver id)

```json
{ "email": "driver1@mail.com", "password": "Driver123", "fullName": "Mohamed", "phoneNumber": "+20100...", "vehicleInfo": "Scooter 123" }
```

### Menu management

| Method & route | Body | Response |
|---|---|---|
| `POST /api/categories` | `{ "name": "Classic", "description": "..." }` | `201` + id |
| `PUT /api/categories/{id}` | `{ "name": "...", "description": "...", "isActive": true }` | `204` |
| `DELETE /api/categories/{id}` | – | `204` (`409` `Category.HasPizzas`) |
| `POST /api/pizzas` | `{ "categoryId": "...", "name": "...", "description": "...", "price": 9.5, "isAvailable": true }` | `201` + id |
| `PUT /api/pizzas/{id}` | same as POST (`isAvailable` required) | `204` |
| `DELETE /api/pizzas/{id}` | – | `204` (soft delete) |
| `POST /api/pizzas/{id}/image` | `multipart/form-data`, field **`file`** (JPEG/PNG/WebP, ≤ 5 MB) | `202` |

Image upload example:

```ts
const form = new FormData();
form.append('file', fileInput.files[0]);
await fetch(`${API}/api/pizzas/${id}/image`, {
  method: 'POST',
  headers: { Authorization: `Bearer ${token}` }, // do NOT set Content-Type yourself
  body: form,
});
```

`202` means the image is being converted to WebP in the background. `imageUrl` changes a few seconds later.

---

## 7. Driver app (role: Driver)

The driver id is taken from the token. Never send it in a request.

### `GET /api/driver/orders`

```json
[
  {
    "deliveryId": "dl1...",
    "orderId": "o1...",
    "orderNumber": "PZ-261110-7KQ2XA",
    "orderStatus": "Ready",
    "deliveryStatus": "Assigned",
    "deliveryAddress": "12 Tahrir St, Cairo",
    "deliveryLatitude": 30.0444,
    "deliveryLongitude": 31.2357,
    "notes": "Ring twice",
    "totalAmount": 16.0,
    "assignedAt": "2026-11-10T12:21:00Z",
    "customerId": "u1...",
    "customerName": "Ahmed Yasser",
    "items": [ { "pizzaName": "Margherita", "quantity": 2 } ]
  }
]
```

Active deliveries come first.

### Delivery steps (all return `204`)

| Step | Endpoint | Delivery status | Order status |
|---|---|---|---|
| 1. Accept | `POST /api/driver/orders/{orderId}/accept` | `Assigned` → `Accepted` | `Ready` |
| 2. Picked up | `POST /api/driver/orders/{orderId}/start` | `Accepted` → `InTransit` | → `OutForDelivery` |
| 3. Handed over | `POST /api/driver/orders/{orderId}/complete` | `InTransit` → `Completed` | → `Delivered` |

A step called in the wrong order returns `409` `Delivery.InvalidState`.

### `POST /api/driver/location` → `204` (send every ~5 s after accepting)

```json
{ "latitude": 30.0501, "longitude": 31.2402, "recordedAt": "2026-11-10T12:30:05Z" }
```

- `recordedAt` is the device time in UTC. It can't be in the future or more than 2 minutes old.
- Limit: about 1 request every 2 seconds per driver (`429` above that).
- `409` `Delivery.StaleLocation`: an older point than the last one. Ignore it.
- `409` `Delivery.NoActiveDelivery`: stop sending location.

---

## 8. Real-time updates (SignalR)

| Item | Value |
|---|---|
| Hub URL | `{BASE_URL}/hubs/order-tracking` |
| Auth | `?access_token=<accessToken>` (the client library adds it) |
| Transport | **WebSockets** (`skipNegotiation: true`) |

```bash
npm i @microsoft/signalr
```

```ts
import { HubConnectionBuilder, HttpTransportType } from '@microsoft/signalr';

const connection = new HubConnectionBuilder()
  .withUrl(`${API}/hubs/order-tracking`, {
    accessTokenFactory: () => getAccessToken() ?? '',
    transport: HttpTransportType.WebSockets,
    skipNegotiation: true,
  })
  .withAutomaticReconnect([0, 2000, 5000, 10000, 30000])
  .build();

connection.on('OrderStatusChanged', (m) => { /* update the status */ });
connection.on('DriverLocationUpdated', (m) => { /* move the map marker */ });
connection.on('DriverAssigned', () => { /* re-fetch the order */ });

await connection.start();
await connection.invoke('JoinOrderGroup', orderId);   // the server checks that you may see this order

connection.onreconnected(async () => {
  await connection.invoke('JoinOrderGroup', orderId); // groups are lost on reconnect
  refetchOrder();                                      // catch events you missed while offline
});

// when leaving the page
await connection.invoke('LeaveOrderGroup', orderId);
await connection.stop();
```

### Client → server

| Method | Argument | Notes |
|---|---|---|
| `JoinOrderGroup` | `orderId` | Throws `"Order not found."` if the user may not see it |
| `LeaveOrderGroup` | `orderId` | |

Admins and drivers join their own groups automatically on connect.

### Server → client events

| Event | Who receives it | Payload |
|---|---|---|
| `OrderCreated` | Admins | `{ orderId, orderNumber, totalAmount, createdAt }` |
| `OrderStatusChanged` | Order group + admins | `{ orderId, status, changedAt, reason }` |
| `DriverAssigned` | Order group + that driver + admins | `{ orderId, driverId, driverName }` |
| `DriverLocationUpdated` | Order group | `{ orderId, latitude, longitude, recordedAt }` |

Check `orderId` in every handler before using the payload. Don't poll; use these events. If the token expires, reconnect with a fresh token.

---

## 9. Status values

| `OrderStatus` | Show as |
|---|---|
| `Pending` | Order placed – waiting for the restaurant |
| `Confirmed` | Confirmed |
| `Preparing` | Preparing your pizza |
| `Ready` | Ready – waiting for the driver |
| `OutForDelivery` | On the way (show the map) |
| `Delivered` | Delivered |
| `Cancelled` | Cancelled (show `cancelledReason`) |

`DeliveryStatus`: `Assigned`, `Accepted`, `InTransit`, `Completed`, `Cancelled`.

---

## 10. Endpoint cheat sheet

| Method | Route | Role |
|---|---|---|
| POST | `/api/auth/register` | public |
| POST | `/api/auth/login` | public |
| POST | `/api/auth/refresh-token` | public |
| POST | `/api/auth/logout` | any logged in |
| GET | `/api/categories` | public |
| POST / PUT / DELETE | `/api/categories[/{id}]` | Admin |
| GET | `/api/pizzas` · `/api/pizzas/{id}` · `/api/pizzas/suggestions` | public |
| POST / PUT / DELETE | `/api/pizzas[/{id}]` · POST `/api/pizzas/{id}/image` | Admin |
| GET / DELETE | `/api/cart` | Customer |
| POST | `/api/cart/items` | Customer |
| PUT / DELETE | `/api/cart/items/{id}` | Customer |
| POST | `/api/orders` | Customer |
| GET | `/api/orders` · `/api/orders/active` | Customer |
| GET | `/api/orders/{id}` · `/api/orders/{id}/driver-location` | owner / driver / admin |
| POST | `/api/orders/{id}/cancel` | Customer |
| GET | `/api/admin/dashboard` · `/api/admin/orders` · `/api/admin/orders/{id}` · `/api/admin/drivers` | Admin |
| PUT | `/api/admin/orders/{id}/status` | Admin |
| POST | `/api/admin/orders/{id}/assign-driver` · `/api/admin/drivers` | Admin |
| GET | `/api/driver/orders` | Driver |
| POST | `/api/driver/orders/{id}/accept` · `/start` · `/complete` · `/api/driver/location` | Driver |
| WS | `/hubs/order-tracking` | any logged in |
| GET | `/health/live` · `/health/ready` | public |

Dev login (Development only): `admin@pizzatracking.local` / `Admin12345`.

## 11. Growth endpoints

| Method | URL | Role | Returns |
|---|---|---|---|
| GET | /api/orders/{id}/eta | order viewer | `{ status, remainingMinutes, estimatedAt, driverLocation }` |
| POST | /api/orders/{id}/reorder | Customer | `{ addedLines, unavailable: [] }` (adds to cart) |
| POST | /api/orders/{id}/share | Customer | `{ token, expiresAt }` (6 hours) |
| GET | /api/track/{token} | public | same shape as eta; 404 if invalid/expired |
| GET | /api/pizzas/{id}/recommendations | public | up to 4 pizzas (may be empty) |
| GET | /api/admin/analytics?days=30 | Admin | `{ totalOrders, revenue, averageOrderValue, cancellationRate, repeatCustomerRate, averageDeliveryMinutes, daily[], ordersByHour[24], topPizzas[] }` |
| GET | /api/admin/forecast | Admin | `{ day, expectedOrdersByHour[24] }` |
| GET | /api/admin/orders/late | Admin | `[{ orderId, orderNumber, status, minutesInStage, targetMinutes }]` |
| DELETE | /api/admin/orders/{id}/driver | Admin | 204 (only before the delivery starts) |
| PUT | /api/driver/availability | Driver | body `{ "isAvailable": false }` -> 204 |

Rates are fractions (0.25 = 25%). Dates are now always UTC with a trailing `Z`.
