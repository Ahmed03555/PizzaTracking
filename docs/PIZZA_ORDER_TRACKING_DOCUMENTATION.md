# Pizza Order Tracking System — Technical Design Document

> **Type:** Blueprint / architecture documentation (no implementation code)
> **Stack:** ASP.NET Core Web API · Clean Architecture · CQRS · MediatR · EF Core · SQL Server · SignalR · Redis · JWT · Docker · GitHub Actions
> **Audience:** A developer who will build the system from scratch using this document.

**Conventions used in this document**

- 🟢 **MVP** = must be in the first version.
- 🔵 **Future** = deliberately postponed.
- 💡 **Recommendation** = a suggested choice, not a requirement from the brief. Where the brief did not specify behavior, the assumption is stated explicitly as an **Assumption**.

---

## Table of Contents

1. Project Overview
2. Project Goals
3. User Roles
4. Main Features
5. Order Lifecycle
6. Architecture
7. CQRS
8. MediatR
9. MediatR Pipeline Behaviors
10. Database Design
11. Entity Relationships (ERD)
12. API Design
13. SignalR
14. SignalR + MediatR Architecture
15. Driver Location Tracking
16. Maps
17. Redis
18. Authentication and Authorization
19. Notifications
20. Customer Order Tracking Page
21. Admin Dashboard
22. Driver Dashboard
23. Error Handling
24. Validation
25. Logging
26. Security
27. Project Structure
28. Design Patterns
29. SOLID Principles
30. Dependency Injection
31. Database Transactions
32. Concurrency
33. Testing Strategy
34. Docker
35. CI/CD
36. Deployment Architecture
37. Real-Time Architecture
38. Complete Order Example
39. MVP vs Future Features
40. Development Phases
41. Technology Stack
42. Important Business Rules
43. API Response Design
44. Pagination, Filtering, Searching
45. API Documentation
46. Performance Considerations
47. Observability
48. Health Checks
49. Kubernetes (Future)
50. Final Architecture Diagram
51. Final Developer Checklist
52. Documentation Rules Compliance

---

# 1. Project Overview

## 1.1 The idea in simple words

The system lets customers order pizza online and **watch the order move through the kitchen and across the map to their door**, in real time. The restaurant manages orders from a dashboard, and delivery drivers use a small app that reports their GPS position.

## 1.2 The business problem

| Problem today | How this system solves it |
|---|---|
| Customers call the restaurant and keep asking "where is my pizza?" | Real-time status and live map. |
| Restaurant staff take orders by phone and make mistakes. | Structured online orders with server-calculated totals. |
| Nobody knows which driver is free or where they are. | Driver assignment and location sharing. |
| No history or visibility of orders. | Persistent order history and an admin dashboard. |

## 1.3 Actors and the basic flow

**Customer**
1. Registers / logs in.
2. Browses categories and pizzas.
3. Adds pizzas to the cart.
4. Creates an order.
5. Receives real-time status updates.
6. After a driver is assigned, tracks the driver.
7. Sees the driver's current location on a map.
8. Receives the final delivery notification.

**Restaurant / Admin**
1. Receives new orders (real time).
2. Reviews order details.
3. Confirms or rejects orders.
4. Updates order status (Preparing, Ready).
5. Assigns a delivery driver.
6. Monitors active orders.
7. Sees driver/location info when needed.

**Delivery Driver**
1. Logs in.
2. Sees assigned orders.
3. Accepts / starts delivery.
4. Updates delivery status.
5. Sends current location.
6. Customer receives location updates in real time.
7. Marks the order as delivered.

## 1.4 Scope statement

A **single restaurant**, **one delivery per driver at a time**, **cash on delivery** (no online payment) in the MVP. These are assumptions to keep the first version small; see §39 for what comes later.

---

# 2. Project Goals

| # | Goal | How it is achieved |
|---|---|---|
| 1 | Online pizza ordering | Catalog, cart, order APIs |
| 2 | Order management | Admin APIs + status workflow |
| 3 | Real-time order status | SignalR group per order |
| 4 | Real-time driver tracking | Driver location API → SignalR → map |
| 5 | Restaurant order management | Admin dashboard + real-time "new order" |
| 6 | Driver management | Driver profile, availability, assignment |
| 7 | Customer notifications | Notification service (SignalR first) |
| 8 | Secure auth | JWT + roles + policies + resource checks |
| 9 | Scalable backend | Stateless API, Redis backplane, Docker |
| 10 | Separation of business logic from infrastructure | Clean Architecture + MediatR |

---

# 3. User Roles

Roles: `Customer`, `Admin`, `Driver`. Each user has **exactly one role** in the MVP (💡 simplest; Identity supports multiple later).

## 3.1 Customer

**Responsibilities:** register/login, browse pizzas and categories, manage cart, create orders, view order history, track active orders, receive real-time updates, track driver location.

**Authorization rules**
- Can read the public catalog (pizzas/categories) — even anonymously (💡 recommended).
- Can only see **their own** cart, orders, and tracking data.
- Can cancel **only their own** order and **only while `Pending`** (see §5).
- Can join a SignalR group **only for their own order**.
- Cannot call any `/api/admin/*` or `/api/driver/*` endpoint.

## 3.2 Admin / Restaurant

**Responsibilities:** manage pizzas and categories, view all orders, confirm/reject orders, update status, assign drivers, monitor active deliveries, manage drivers (if needed).

**Authorization rules**
- Full access to catalog write endpoints.
- Can read all orders; can change status along the allowed workflow only.
- Only Admin can assign a driver.
- Can subscribe to the `admins` SignalR group (new orders, active deliveries).
- Cannot send driver locations (that is the driver's job).

## 3.3 Delivery Driver

**Responsibilities:** login, view assigned deliveries, accept delivery, update delivery status, send location, complete delivery.

**Authorization rules**
- Sees **only deliveries assigned to them**.
- Can update status/location **only for their own active delivery**.
- Cannot confirm/cancel orders or change catalog.
- Can only set driver-owned transitions: `Ready → OutForDelivery` and `OutForDelivery → Delivered`.

## 3.4 Permission matrix

| Capability | Anonymous | Customer | Driver | Admin |
|---|:-:|:-:|:-:|:-:|
| Browse catalog | ✅ | ✅ | ✅ | ✅ |
| Manage catalog | ❌ | ❌ | ❌ | ✅ |
| Own cart | ❌ | ✅ | ❌ | ❌ |
| Create / view own orders | ❌ | ✅ | ❌ | ❌ |
| Cancel own order (Pending only) | ❌ | ✅ | ❌ | ✅* |
| View all orders | ❌ | ❌ | ❌ | ✅ |
| Update order status | ❌ | ❌ | Limited | ✅ |
| Assign driver | ❌ | ❌ | ❌ | ✅ |
| Send driver location | ❌ | ❌ | ✅ (own) | ❌ |
| Track driver location | ❌ | ✅ (own order) | ❌ | ✅ |

\* Admin "reject" is the admin-side equivalent of cancel.

---

# 4. Main Features

Legend: 🟢 MVP · 🔵 Future.

## 4.1 Authentication
- 🟢 Register, Login, JWT access token, Refresh token, Logout (revoke refresh token), password hashing, role-based authorization.
- 🔵 Email confirmation, password reset, 2FA, social login.

## 4.2 Pizza management
- 🟢 Create / Update / Delete (soft delete 💡) / Get / Get all (paged) / Search by name / Filter by category.
- 🔵 Sizes & toppings, images CDN, availability schedule.

## 4.3 Category management
- 🟢 Create / Update / Delete / List.

## 4.4 Cart
- 🟢 Add pizza, Remove pizza, Update quantity, Clear cart, Calculate total (server-side).

## 4.5 Orders
- 🟢 Create, Get by id, Get customer orders, Get active order, Cancel (when allowed), Update status, Assign driver, Complete.

## 4.6 Delivery
- 🟢 Assign driver, driver receives delivery, driver updates delivery state, driver sends location, customer tracks driver.

## 4.7 Notifications
- 🟢 New order, Confirmed, Preparing, Ready, Driver assigned, Out for delivery, Delivered (via SignalR).
- 🔵 Email, push.

---

# 5. Order Lifecycle

## 5.1 Diagram

```text
Pending
   ↓
Confirmed
   ↓
Preparing
   ↓
Ready
   ↓
OutForDelivery
   ↓
Delivered

Pending → Cancelled      (customer cancel or admin reject)
```

## 5.2 Status definitions

| Status | Meaning |
|---|---|
| **Pending** | Order created, waiting for the restaurant to accept it. |
| **Confirmed** | Restaurant accepted the order. |
| **Preparing** | Kitchen is making the pizzas. |
| **Ready** | Pizzas are done and waiting for pickup by the driver. |
| **OutForDelivery** | Driver picked up the order and is on the way. Live tracking is active. |
| **Delivered** | Driver completed delivery. Terminal state. |
| **Cancelled** | Order cancelled/rejected. Terminal state. |

## 5.3 Per-status detail

| Status | Who can set it | What happens on change | Notification | SignalR event | Customer can cancel? | Driver involved? |
|---|---|---|---|---|---|---|
| Pending | System (on create) | Order saved, total computed, cart cleared | "New order" → admins; "Order placed" → customer | `OrderCreated` (to `admins`) | ✅ Yes | No |
| Confirmed | Admin | Timestamp saved | "Order confirmed" | `OrderConfirmed` | ❌ No (customer must call restaurant; 💡 admin may cancel) | No |
| Preparing | Admin | Timestamp saved | "Preparing" | `OrderPreparing` | ❌ | No |
| Ready | Admin | Order becomes eligible for driver assignment | "Ready" | `OrderReady` | ❌ | Assignment happens now or just before |
| *(assign driver)* | Admin | Delivery row created, driver marked busy | "Driver assigned" | `DriverAssigned` | ❌ | ✅ Driver notified |
| OutForDelivery | Driver (after accept) | Delivery `InTransit`; location sharing allowed | "Out for delivery" | `OrderOutForDelivery` | ❌ | ✅ |
| Delivered | Driver (complete) | Delivery completed, driver freed, location cleared | "Delivered" | `OrderDelivered` | ❌ | ✅ |
| Cancelled | Customer (Pending only) / Admin | Reason stored; no further transitions | "Order cancelled" | `OrderCancelled` | n/a | No |

**Assumption:** the brief lists "assign driver" as a separate action. This document models it as an **action on a `Ready` order** (it creates a `Delivery`) rather than as an `Order.Status` value, so the status enum stays exactly the one recommended in the brief. The delivery has its own small state machine (§10).

## 5.4 Status transition table

| From \ To | Confirmed | Preparing | Ready | OutForDelivery | Delivered | Cancelled |
|---|:-:|:-:|:-:|:-:|:-:|:-:|
| **Pending** | Admin | ❌ | ❌ | ❌ | ❌ | Customer / Admin |
| **Confirmed** | — | Admin | ❌ | ❌ | ❌ | ❌ (💡 Admin only, optional) |
| **Preparing** | ❌ | — | Admin | ❌ | ❌ | ❌ |
| **Ready** | ❌ | ❌ | — | Assigned driver | ❌ | ❌ |
| **OutForDelivery** | ❌ | ❌ | ❌ | — | Assigned driver | ❌ |
| **Delivered** | terminal | | | | | |
| **Cancelled** | terminal | | | | | |

All other transitions are rejected with a business-rule error (HTTP 409/422, §23). Skipping steps is not allowed.

---

# 6. Architecture

## 6.1 Layers

```text
PizzaTracking.Domain
PizzaTracking.Application
PizzaTracking.Infrastructure
PizzaTracking.WebAPI
```

## 6.2 Dependency direction

```text
WebAPI ──────────► Application ──────────► Domain
   │                    ▲
   └──► Infrastructure ─┘ (implements Application interfaces, references Domain)
```

Rules:
- **Domain** depends on nothing.
- **Application** depends only on Domain. It defines **interfaces** (e.g., `IApplicationDbContext`, `IRealtimeNotifier`, `ICacheService`, `ITokenService`).
- **Infrastructure** implements those interfaces and depends on Application + Domain.
- **WebAPI** is the composition root: it wires Infrastructure to Application via DI.

*Why:* business rules are testable without a database or web server, and infrastructure (Redis, SignalR, EF) can change without touching business logic.

## 6.3 Layer responsibilities

### Domain
- Entities (`Order`, `Pizza`, `Delivery`, …), enums (`OrderStatus`), value objects (`Money`, `GeoPoint` — only if they add value), domain rules (e.g., `Order.CanTransitionTo(...)`), domain exceptions.
- **No** EF attributes, **no** MediatR, **no** SignalR.

### Application
- CQRS commands/queries, MediatR handlers, DTOs, FluentValidation validators, pipeline behaviors, interfaces for infrastructure, business orchestration.

### Infrastructure
- EF Core `DbContext` + configurations + migrations, optional repositories, Redis implementation, JWT/Identity implementation, SignalR notifier implementation (uses `IHubContext`), map-provider adapters, email/push adapters (future).

### WebAPI
- Controllers (thin), SignalR hub(s), authentication/authorization setup, global exception middleware, Swagger, CORS, rate limiting, DI registration, health checks.

> 💡 **Recommendation:** Because the Hub class lives in WebAPI (it must reference ASP.NET Core SignalR), the *notifier implementation* that uses `IHubContext<OrderTrackingHub>` should also live in WebAPI (or reference the hub via a small abstraction). Simplest: the notifier implementation sits in `Infrastructure/SignalR` using `IHubContext<THub>` with a **hub type defined in WebAPI** registered through a thin generic wrapper — or, simpler still, put `OrderTrackingHub` itself in Infrastructure/SignalR and map it from WebAPI. Pick one and keep it consistent; this document uses the latter structure shown in §27 with the hub in WebAPI and the notifier in WebAPI/Realtime.

---

# 7. CQRS

## 7.1 Simple explanation

**CQRS** = *separate the code that changes data (Commands) from the code that reads data (Queries).*

Think of a restaurant: the waiter writing an order (command) and the board showing today's menu (query) are different jobs with different needs.

## 7.2 Commands (change state)

```text
CreateOrderCommand
CancelOrderCommand
ConfirmOrderCommand
UpdateOrderStatusCommand
AssignDriverCommand
AcceptDeliveryCommand
UpdateDriverLocationCommand
CompleteDeliveryCommand
CreatePizzaCommand
UpdatePizzaCommand
DeletePizzaCommand
```

Rules for commands:
- Named as an imperative verb phrase.
- Run validation → business rules → persist → raise notification.
- Return minimal data (an ID or a small result), not whole read models.
- Executed inside a transaction when they modify several rows.

## 7.3 Queries (read only)

```text
GetPizzaByIdQuery
GetPizzasQuery
GetCategoriesQuery
GetOrderByIdQuery
GetCustomerOrdersQuery
GetActiveOrdersQuery
GetDriverOrdersQuery
GetDriverLocationQuery
```

Rules for queries:
- Never modify state.
- Use `AsNoTracking()` and **projection to DTOs** (no entity graphs returned to the API).
- Can use Redis cache.

## 7.4 Why separate them?

| Reason | Explanation |
|---|---|
| Different shapes | Writes need rich domain objects; reads need flat DTOs. |
| Different optimization | Reads: caching, no tracking. Writes: transactions, concurrency checks. |
| Clarity | Each use case = one small class pair. |
| Testability | Test a command's business rules without worrying about read formatting. |
| Growth path | You can later give reads their own store without changing writes. |

> 💡 **Practical level:** The MVP uses **one database** and **one DbContext** for both sides. This is "CQRS-lite": separate *code paths*, not separate *databases*. Do not introduce event sourcing or separate read stores.

---

# 8. MediatR

## 8.1 Concepts

| Term | Meaning |
|---|---|
| `IRequest<TResponse>` | Marker interface for a command or query that returns `TResponse`. |
| `IRequestHandler<TRequest, TResponse>` | The single class that handles one request type. |
| `IMediator` | Full mediator interface (send, publish, stream). |
| `ISender` | Narrow interface with only `Send(...)`. 💡 Controllers should inject `ISender` — least privilege. |
| Command | An `IRequest` that changes state. |
| Query | An `IRequest` that only reads. |
| Handler | Executes business logic for exactly one request. |
| `INotification` / `INotificationHandler` | One-to-many events (e.g., `OrderStatusChangedEvent`). 💡 Useful for decoupling notifications. |

## 8.2 Request flow

```text
Controller
    ↓
MediatR (ISender)
    ↓
Pipeline Behaviors (validation, logging, ...)
    ↓
Command / Query
    ↓
Handler
    ↓
Business Logic (domain rules)
    ↓
IApplicationDbContext (EF Core) / Repository
    ↓
Database
```

## 8.3 Conceptual shape (pseudocode only)

```text
Command:   CreateOrderCommand { DeliveryAddress, Notes } : IRequest<OrderId>
Handler:   CreateOrderCommandHandler : IRequestHandler<CreateOrderCommand, OrderId>
Controller: POST /api/orders → sender.Send(new CreateOrderCommand(...)) → 201 Created
```

## 8.4 Create Order

```text
POST /api/orders
       ↓
CreateOrderCommand
       ↓
Validation behavior (FluentValidation: input rules)
       ↓
CreateOrderCommandHandler
       ↓
Load cart items for current user
       ↓
Validate pizzas exist + available
       ↓
Calculate Total (server-side, using current DB prices; snapshot price into OrderItem)
       ↓
Save Order + OrderItems (one transaction), clear cart
       ↓
Publish OrderCreated notification
       ↓
Notify Restaurant (admins group)
```

## 8.5 Update Order Status

```text
Admin
 ↓
UpdateOrderStatusCommand
 ↓
Handler
 ↓
Load order (with concurrency token)
 ↓
Validate Status Transition (domain rule)
 ↓
Update Database
 ↓
Notify via IRealtimeNotifier (SignalR)
 ↓
Customer receives event
```

## 8.6 Update Driver Location

```text
Driver
 ↓
UpdateDriverLocationCommand
 ↓
Handler
 ↓
Validate Driver (identity from JWT, not from request body)
 ↓
Validate active delivery belongs to this driver
 ↓
Save/Update Location (Redis latest; DB throttled)
 ↓
SignalR (group order-{orderId})
 ↓
Customer Map
```

## 8.7 How MediatR talks to SignalR without coupling

The Handler **never references a Hub or `IHubContext`**. It depends on an **Application-layer interface**:

```text
Application:     IRealtimeNotifier  (e.g., OrderStatusChanged, DriverLocationUpdated, NewOrderReceived)
Infrastructure/WebAPI: SignalRRealtimeNotifier : IRealtimeNotifier  (uses IHubContext<OrderTrackingHub>)
```

Benefits: handlers are unit-testable with a fake notifier; SignalR can be replaced by push notifications/WebSockets without editing handlers.

Two options for triggering notifications:
1. **Direct call** — handler calls `IRealtimeNotifier` after saving. 💡 **Recommended for MVP** (simple, explicit).
2. **MediatR notification** — handler publishes `OrderStatusChangedEvent`; separate `INotificationHandler`s call the notifier. Good when multiple reactions (SignalR + email + audit) exist. 🔵 Adopt when a second consumer appears.

---

# 9. MediatR Pipeline Behaviors

Pipeline behaviors wrap every request (like middleware around handlers).

| Behavior | Purpose | MVP? | Notes |
|---|---|:-:|---|
| **ValidationBehavior** | Runs all FluentValidation validators for the request; throws a `ValidationException` before the handler executes. | 🟢 | Core. Keeps handlers free from input checks. |
| **LoggingBehavior** | Logs request name, user ID, duration, and failures (never log sensitive fields like passwords/tokens). | 🟢 | Use `ILogger`. |
| **PerformanceBehavior** | Logs a warning if a request exceeds a threshold (e.g., 500 ms). | 🟢 (cheap) | Helps find slow queries early. |
| **TransactionBehavior** | Wraps **commands only** in a DB transaction. | 🔵 / optional | See §31. 💡 For MVP, `SaveChangesAsync` is already atomic; use an explicit transaction only for multi-step handlers. Do **not** apply to queries. |
| **CachingBehavior** | Caches queries marked `ICacheable`. | 🔵 | Redis caching can be done in handlers first. |

Recommended registration order (outermost → innermost): `Logging → Performance → Validation → (Transaction) → Handler`.

> 💡 Avoid putting authorization logic in a behavior unless you need declarative `[Authorize]`-style attributes on requests; resource-based checks (e.g., "is this *your* order?") belong in handlers/domain.

---

# 10. Database Design

**Database:** SQL Server. **ORM:** EF Core (code-first, Fluent API configurations in Infrastructure).

## 10.1 Simplifications from the brief's entity list

| Brief entity | Decision |
|---|---|
| User, Role | 💡 Use **ASP.NET Core Identity** tables (`AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`). Do not build custom User/Role tables. |
| OrderStatus | Implemented as an **enum** column on `Order` (not a table). A lookup table adds joins with no value. |
| Cart / CartItem | Kept; server-side cart so it survives devices. |
| Driver | Kept as a **profile** linked 1:1 to a User with role Driver. |
| Delivery | Kept: represents a driver's assignment to an order. |
| DriverLocation | See §10.4 — MVP stores the **latest** location only. |
| RefreshToken | Kept. |
| Notification | 🔵 Optional in MVP. Needed only if you want a notification inbox/history; SignalR events alone don't need it. |

## 10.2 Entities

### User (Identity: `AspNetUsers`, extended)
- **Purpose:** an account (customer, admin, or driver).
- **Fields:** `Id (PK, Guid)`, `Email`, `UserName`, `PasswordHash`, `FullName`, `PhoneNumber`, `CreatedAt`, `IsActive`.
- **Relationships:** 1─* Order, 1─1 Cart, 0..1─1 Driver profile, 1─* RefreshToken.

### Role (Identity)
- **Purpose:** `Customer`, `Admin`, `Driver`. Seeded at startup.

### Category
- **Purpose:** groups pizzas (Classic, Spicy, Vegetarian…).
- **Fields:** `Id (PK)`, `Name (unique)`, `Description`, `IsActive`.
- **Relationships:** 1─* Pizza.

### Pizza
- **Purpose:** a menu item.
- **Fields:** `Id (PK)`, `CategoryId (FK)`, `Name`, `Description`, `Price (decimal 18,2)`, `ImageUrl`, `IsAvailable`, `IsDeleted` (soft delete), `RowVersion`.
- **Relationships:** *─1 Category; 1─* OrderItem; 1─* CartItem.
- **Indexes:** `(CategoryId)`, `(Name)`.

### Cart
- **Purpose:** one active cart per customer.
- **Fields:** `Id (PK)`, `UserId (FK, unique)`, `UpdatedAt`.
- **Relationships:** 1─1 User, 1─* CartItem.

### CartItem
- **Purpose:** a pizza and quantity inside a cart.
- **Fields:** `Id (PK)`, `CartId (FK)`, `PizzaId (FK)`, `Quantity`.
- **Constraint:** unique `(CartId, PizzaId)` — adding the same pizza again increases quantity.
- **Note:** price is **not** stored here; it is read from `Pizza` at calculation time.

### Order
- **Purpose:** a customer's placed order.
- **Fields:** `Id (PK)`, `OrderNumber` (human-friendly, unique), `CustomerId (FK User)`, `Status (enum)`, `TotalAmount`, `DeliveryAddress`, `DeliveryLatitude`, `DeliveryLongitude`, `Notes`, `CreatedAt`, `ConfirmedAt`, `PreparingAt`, `ReadyAt`, `OutForDeliveryAt`, `DeliveredAt`, `CancelledAt`, `CancelReason`, `RowVersion` (concurrency token).
- **Relationships:** *─1 User; 1─* OrderItem; 1─0..1 Delivery.
- **Indexes:** `(CustomerId, CreatedAt desc)`, `(Status, CreatedAt)`.

### OrderItem
- **Purpose:** a line in an order, with **snapshot** data.
- **Fields:** `Id (PK)`, `OrderId (FK)`, `PizzaId (FK)`, `PizzaNameSnapshot`, `UnitPrice` (snapshot), `Quantity`, `LineTotal`.
- **Why snapshot:** later price/name changes must not alter historical orders.

### Driver
- **Purpose:** driver profile and availability.
- **Fields:** `Id (PK)`, `UserId (FK, unique)`, `VehicleInfo`, `IsAvailable`, `IsActive`.
- **Relationships:** 1─1 User; 1─* Delivery.

### Delivery
- **Purpose:** the assignment of one driver to one order and its delivery progress.
- **Fields:** `Id (PK)`, `OrderId (FK, unique)`, `DriverId (FK)`, `Status (enum: Assigned, Accepted, InTransit, Completed, Cancelled)`, `AssignedAt`, `AcceptedAt`, `StartedAt`, `CompletedAt`, `LastLatitude`, `LastLongitude`, `LastLocationAt`, `RowVersion`.
- **Relationships:** 1─1 Order (0..1 from the order side); *─1 Driver; 1─* DriverLocation (future).
- **Constraint (recommended):** filtered unique index so a driver has **at most one** non-terminal delivery (`DriverId` where `Status IN (Assigned, Accepted, InTransit)`). Enforces "driver cannot accept multiple conflicting deliveries" at the DB level.

### DriverLocation 🔵/optional history
- **Purpose:** historical GPS points for a delivery (route replay, audit).
- **Fields:** `Id (PK)`, `DeliveryId (FK)`, `Latitude`, `Longitude`, `RecordedAt`, `Accuracy?`, `Speed?`.

### RefreshToken
- **Fields:** `Id (PK)`, `UserId (FK)`, `TokenHash`, `ExpiresAt`, `CreatedAt`, `RevokedAt`, `ReplacedByTokenHash`, `CreatedByIp`.
- **Note:** store a **hash** of the token, never the raw token.

### Notification 🔵/optional
- **Fields:** `Id (PK)`, `UserId (FK)`, `Type`, `Title`, `Message`, `OrderId?`, `IsRead`, `CreatedAt`.

## 10.3 Relationships summary

```text
Category 1 ─── * Pizza
User     1 ─── * Order
Order    1 ─── * OrderItem
Pizza    1 ─── * OrderItem
Order    1 ─── 0..1 Delivery
Driver   1 ─── * Delivery
Delivery 1 ─── * DriverLocation   (future/optional)
User     1 ─── 1 Cart ─── * CartItem ─── * Pizza
User     1 ─── 0..1 Driver
User     1 ─── * RefreshToken
```

## 10.4 Should DriverLocation be stored permanently?

| Option | Pros | Cons |
|---|---|---|
| **A. Latest only** (Redis + `Delivery.LastLatitude/Longitude/LastLocationAt`) | Tiny writes, simple, enough for live map | No route history |
| **B. Full history table** | Route replay, analytics, disputes | Many rows (1 driver × 12 points/min × 30 min = 360 rows per delivery), more storage/indexing |

💡 **MVP recommendation: Option A.** Store the latest point in Redis (fast, overwritten) and persist a *throttled* copy on the `Delivery` row (e.g., every 30–60 s or when status changes) so the position survives a Redis restart. Add the `DriverLocation` history table in the future only if analytics/replay is required, and then purge it after N days.

---

# 11. Entity Relationships (ERD-style)

```text
 ┌──────────┐ 1        * ┌───────────┐ 1        * ┌────────────┐ *        1 ┌─────────┐ *      1 ┌──────────┐
 │   User   │────────────│   Order   │────────────│ OrderItem  │────────────│  Pizza  │──────────│ Category │
 └──────────┘            └───────────┘            └────────────┘            └─────────┘          └──────────┘
   │ 1   │ 1                  │ 1
   │     │                    │
   │ 0..1│ 1                  │ 0..1
 ┌──────────┐  ┌──────┐   ┌───────────┐ *        1 ┌──────────┐
 │  Driver  │  │ Cart │   │ Delivery  │────────────│  Driver  │
 └──────────┘  └──────┘   └───────────┘            └──────────┘
                  │ 1           │ 1
                  │ *           │ *
              ┌──────────┐  ┌────────────────┐
              │ CartItem │  │ DriverLocation │ (future history)
              └──────────┘  └────────────────┘
```

Text form:

```text
User
 |1
 |*
Order ──1──0..1── Delivery ──*──1── Driver ──1──1── User(role=Driver)
 |1                 |1
 |*                 |*
OrderItem         DriverLocation (future)
 |*
 |1
Pizza
 |*
 |1
Category
```

**Delivery relationships explained**
- An order has **zero or one** delivery (zero until a driver is assigned; if a driver is reassigned, 💡 update the same delivery or mark the old one `Cancelled` and create a new one — pick one; reassignment is 🔵 Future).
- A driver can have **many deliveries over time**, but only **one active** at once.
- A delivery owns the latest known location (MVP) and, later, many `DriverLocation` points.

---

# 12. API Design

Base path `/api`. JSON. Versioning 🔵 (`/api/v1` later). Authorization column uses roles.

## 12.1 Authentication

| Endpoint | Description | Auth |
|---|---|---|
| `POST /api/auth/register` | Register a customer | Anonymous |
| `POST /api/auth/login` | Returns access + refresh token | Anonymous |
| `POST /api/auth/refresh-token` | Exchange refresh token for new pair (rotation) | Anonymous (needs valid refresh token) |
| `POST /api/auth/logout` | Revokes refresh token | Authenticated |

Admin/Driver accounts are created by seeding or an admin-only endpoint (`POST /api/admin/drivers`, 🟢 minimal) — **never** through public registration with a role parameter.

## 12.2 Pizzas

| Endpoint | Description | Auth |
|---|---|---|
| `GET /api/pizzas` | Paged list; query: `search`, `categoryId`, `pageNumber`, `pageSize` | Anonymous |
| `GET /api/pizzas/{id}` | Details | Anonymous |
| `POST /api/pizzas` | Create | Admin |
| `PUT /api/pizzas/{id}` | Update | Admin |
| `DELETE /api/pizzas/{id}` | Soft delete | Admin |

## 12.3 Categories

| Endpoint | Description | Auth |
|---|---|---|
| `GET /api/categories` | List | Anonymous |
| `POST /api/categories` | Create | Admin |
| `PUT /api/categories/{id}` | Update | Admin |
| `DELETE /api/categories/{id}` | Delete (blocked if pizzas exist, or soft delete) | Admin |

## 12.4 Cart

| Endpoint | Description | Auth |
|---|---|---|
| `GET /api/cart` | Cart with computed total | Customer |
| `POST /api/cart/items` | Add pizza `{pizzaId, quantity}` | Customer |
| `PUT /api/cart/items/{id}` | Update quantity | Customer (own cart item) |
| `DELETE /api/cart/items/{id}` | Remove item | Customer (own) |
| `DELETE /api/cart` | Clear cart | Customer |

## 12.5 Orders

| Endpoint | Description | Auth |
|---|---|---|
| `POST /api/orders` | Create order from the current cart + delivery info | Customer |
| `GET /api/orders` | Own orders (paged; filter `status`, `date`) | Customer |
| `GET /api/orders/{id}` | Own order details + driver info if assigned | Customer (owner) |
| `GET /api/orders/active` | 💡 Own active order (added from the brief's "Get active order") | Customer |
| `POST /api/orders/{id}/cancel` | Cancel (Pending only) | Customer (owner) |
| `GET /api/orders/{id}/driver-location` | Latest driver location (for initial map load / reconnect) | Customer (owner) |

## 12.6 Admin

| Endpoint | Description | Auth |
|---|---|---|
| `GET /api/admin/orders` | All orders, paged; filters `status`, `date`, `search` | Admin |
| `GET /api/admin/orders/{id}` | Full details | Admin |
| `PUT /api/admin/orders/{id}/status` | Change status (Confirmed / Preparing / Ready / Cancelled(reject)) | Admin |
| `POST /api/admin/orders/{id}/assign-driver` | Assign a driver `{driverId}` | Admin |
| `GET /api/admin/drivers` | 💡 List drivers + availability | Admin |

## 12.7 Driver

| Endpoint | Description | Auth |
|---|---|---|
| `GET /api/driver/orders` | Deliveries assigned to the current driver | Driver |
| `POST /api/driver/orders/{id}/accept` | Accept the assigned delivery | Driver (assigned only) |
| `PUT /api/driver/orders/{id}/status` | Start delivery (`OutForDelivery`) | Driver (assigned only) |
| `POST /api/driver/location` | Send `{latitude, longitude, timestamp}` | Driver (active delivery only) |
| `POST /api/driver/orders/{id}/complete` | Mark delivered | Driver (assigned only) |

## 12.8 Authorization summary

- Policy-based: `RequireCustomer`, `RequireAdmin`, `RequireDriver`.
- **Resource ownership** checks are done inside handlers (e.g., `order.CustomerId == currentUserId`) → return **404** (not 403) for other users' resources to avoid leaking existence. 💡
- The **driver ID** and **customer ID** always come from the JWT (`ICurrentUserService`), never from the request body.

---

# 13. SignalR

## 13.1 What is SignalR?

An ASP.NET Core library for **server-to-client push** over a persistent connection. It automatically uses WebSockets, falling back to Server-Sent Events or Long Polling.

## 13.2 Why not just HTTP polling?

| Polling | SignalR |
|---|---|
| Client asks every N seconds "anything new?" | Server pushes only when something changes |
| Wasted requests, delayed updates | Instant updates |
| Heavy load as users scale | One lightweight connection per client |

## 13.3 Vocabulary

| Term | Meaning |
|---|---|
| **Hub** | Server class clients connect to (`OrderTrackingHub`). |
| **ConnectionId** | Unique ID per connection (one browser tab = one connection). |
| **Clients** | Proxy used to send messages: `All`, `Caller`, `User(userId)`, `Group(name)`. |
| **Groups** | Named sets of connections; messages go to everyone in the group. |
| **Context** | Info about the current connection (`ConnectionId`, `User`, `UserIdentifier`). |
| **User** | The authenticated principal (ID from JWT `sub`/NameIdentifier claim). |
| **IHubContext** | Lets *non-hub* code (handlers/services) send messages without a Hub instance. |

## 13.4 Hub

`OrderTrackingHub` (WebAPI), route e.g. `/hubs/order-tracking`.

**Client → Server methods (kept minimal)**
- `JoinOrderGroup(orderId)` — customer/admin/driver subscribes to `order-{orderId}` after server-side authorization.
- `LeaveOrderGroup(orderId)`.

On connect (`OnConnectedAsync`), by role:
- Admin → automatically added to group `admins`.
- Driver → automatically added to group `driver-{driverId}` (to receive new assignments).
- Customer → added to `user-{userId}` (personal notifications); joins order groups explicitly.

**Server → Client events**

| Event | Sent to | Payload (conceptual) |
|---|---|---|
| `OrderCreated` | `admins` | orderId, orderNumber, total, createdAt |
| `OrderConfirmed` | `order-{id}` | orderId, status, at |
| `OrderPreparing` | `order-{id}` | orderId, status, at |
| `OrderReady` | `order-{id}` | orderId, status, at |
| `DriverAssigned` | `order-{id}`, `driver-{driverId}`, `admins` | orderId, driver name/phone (limited) |
| `OrderOutForDelivery` | `order-{id}`, `admins` | orderId, status, at |
| `DriverLocationUpdated` | `order-{id}` | orderId, latitude, longitude, timestamp |
| `OrderDelivered` | `order-{id}`, `admins` | orderId, deliveredAt |
| `OrderCancelled` | `order-{id}`, `admins` | orderId, reason |

💡 A single generic event (`OrderStatusChanged` with a status field) plus `DriverLocationUpdated` is simpler for clients; the per-status names above are listed because the brief requested them. Either is acceptable — choose one and document it for the frontend.

## 13.5 Customer status-update flow

```text
Customer opens order tracking page
        ↓
Connects to SignalR (JWT sent)
        ↓
Calls JoinOrderGroup(orderId) → server verifies ownership
        ↓
Joins group: order-{orderId}
        ↓
Admin changes order status
        ↓
Backend processes command (validates, saves)
        ↓
Notifier sends event to group order-{orderId}
        ↓
Customer receives update → UI updates
```

## 13.6 Driver location flow

```text
Driver
   ↓
Sends location (HTTP POST /api/driver/location)
   ↓
Backend (command handler)
   ↓
Notifier → SignalR
   ↓
Group order-{orderId}
   ↓
Customer
   ↓
Map marker moves
```

> 💡 **Recommendation:** drivers send location through **HTTP POST**, not through the Hub. HTTP gives free authentication, validation, rate limiting, logging and works the same for mobile apps and background services; and it keeps the Hub tiny. (A Hub method would also work; document the choice if changed.)

## 13.7 Authentication with SignalR

Browsers cannot set the `Authorization` header on WebSocket upgrade requests. Therefore:
- The client passes the JWT as the **`access_token` query-string parameter** when connecting.
- The server's JWT bearer `OnMessageReceived` event reads `access_token` **only for requests to the hub path** (`/hubs/...`) and assigns it to the context token.
- Hub class is decorated with `[Authorize]`.
- ⚠️ Query-string tokens can appear in server logs → configure logging to **not log query strings** for hub paths and keep access tokens short-lived (§18).
- If the access token expires while connected, the client reconnects with a fresh token (automatic reconnect + token factory on the client).

## 13.8 Preventing cross-customer group access

Never trust the `orderId` from the client. In `JoinOrderGroup`:

```text
1. Read userId and role from Context.User (JWT).
2. Admin → allowed.
3. Customer → allowed only if Order.CustomerId == userId.
4. Driver → allowed only if the order's Delivery.DriverId == their driver id.
5. Otherwise → reject (throw HubException "Not found/forbidden"), do NOT add to group.
```

The authorization check should be done by a query handler (e.g., `CanAccessOrderQuery`) via MediatR so the rule lives in the Application layer, not duplicated in the Hub. Group names are not secret, so security must come from this check.

---

# 14. SignalR + MediatR Architecture

**Principle:** The Hub is a **transport**, not a place for business logic.

```text
Controller / Hub
       ↓
MediatR
       ↓
Command
       ↓
Handler
       ↓
Business Logic (domain rules)
       ↓
Database (commit)
       ↓
Notification Service (IRealtimeNotifier)
       ↓
SignalR (IHubContext)
       ↓
Clients
```

- The **handler** performs the business operation and **commits first**, then calls the notifier. 💡 Never push a real-time event for data that failed to save.
- The **notifier** has one job: translate an application event into a SignalR message (group, event name, payload).
- A notification failure (e.g., connection dropped) should be **caught and logged** but must **not** roll back a successfully saved business change.
- Hub methods that need data/logic (e.g., `JoinOrderGroup`) call `ISender.Send(query)` rather than touching `DbContext`.

**Why this is maintainable and testable**
- Handlers are tested with a fake `IRealtimeNotifier` (verify "notifier called with status Confirmed").
- The Hub can be replaced/extended (mobile push) without touching business rules.
- No circular dependency: Application never references SignalR packages.

---

# 15. Driver Location Tracking

## 15.1 Flow

```text
Driver Mobile/Web App
        ↓
GPS Location (device)
        ↓
API (POST /api/driver/location)
        ↓
UpdateDriverLocationCommand
        ↓
Handler
        ↓
Validate Driver + Delivery (active, belongs to driver)
        ↓
Update Location (Redis latest; throttled DB)
        ↓
SignalR → group order-{orderId}
        ↓
Customer
        ↓
Map
```

## 15.2 Data in a location update

| Field | Source | Notes |
|---|---|---|
| Latitude | Device | −90…90 |
| Longitude | Device | −180…180 |
| Timestamp | Device (UTC) | Server also records its own receive time; reject points older than the last accepted one (out-of-order). |
| Driver ID | **JWT** (not request body) | Prevents spoofing. |
| Delivery ID / Order ID | Looked up server-side from the driver's single active delivery | The request does not need to send it; if it does, it must match. |

Optional (🔵): accuracy, speed, heading.

## 15.3 Update frequency

| Interval | Smoothness | Battery/Data | Server load (1,000 active drivers) | Verdict |
|---|---|---|---|---|
| Every 1 s | Very smooth | Heavy | ~1,000 req/s | Overkill for pizza delivery |
| **Every 5 s** | Smooth enough | Moderate | ~200 req/s | 💡 **Recommended MVP** |
| Every 10 s | Slightly jumpy | Light | ~100 req/s | Acceptable fallback |

💡 **MVP: 5 seconds** while the delivery is `InTransit`. The frontend can animate (interpolate) the marker between points so it looks continuous. Do **not** send location when no active delivery exists.

## 15.4 Avoiding unnecessary database writes

1. **Redis holds the latest location** (key `order:{id}:latest-location`, TTL e.g. 2 h) — overwritten on each update; no DB involvement.
2. **Persist to SQL only occasionally**: every 30–60 s, or on status change/completion (update `Delivery.Last*` columns).
3. **Skip insignificant movement**: ignore updates where the distance from the last point is < ~10 m (driver stopped at a light) — still refresh a "last seen" timestamp in Redis.
4. **Reject out-of-order/stale** points.
5. **Throttle per driver** with rate limiting (e.g., max 1 request per 2 s).
6. **No history table in MVP** (§10.4).

---

# 16. Maps

## 16.1 Comparison

| Criterion | Google Maps Platform | Mapbox | OpenStreetMap (+ Leaflet / MapLibre) |
|---|---|---|---|
| **Cost** | Pay-as-you-go after monthly credit; can get expensive at scale | Free tier for map loads/requests, then pay-as-you-go | Data is free; public tile servers have usage policies; commercial tile hosting (MapTiler, Stadia, self-host) costs money |
| **API availability** | Very broad (Maps JS, Directions, Geocoding, Places, Distance Matrix) | Broad (GL JS, Directions, Geocoding, Matrix, Navigation) | Not one vendor: Leaflet/MapLibre for display; Nominatim (geocoding), OSRM/Valhalla/OpenRouteService (routing) |
| **Maps quality** | Excellent, familiar | Excellent, highly customizable styles | Good; depends on tile provider |
| **Routing** | Excellent, traffic-aware | Very good, traffic available | Good (OSRM/ORS), traffic limited |
| **Geocoding** | Best-in-class | Good | Nominatim: free but strict rate limits; self-host for volume |
| **Ease of integration** | Very easy, great docs | Easy | Leaflet is very easy for basic markers; routing/geocoding need extra services |
| **Scalability** | Excellent (cost grows) | Excellent | Depends on your hosting choices |

## 16.2 Recommendation (💡)

**MVP: OpenStreetMap tiles displayed with Leaflet** (frontend only) — because the MVP only needs to **show a marker moving on a map**: no routing, no ETA, no billing account, no vendor lock-in. Use a tile provider that allows production use (not the public OSM tile server for heavy traffic).

**Upgrade path:** if ETA/routing/geocoding/traffic are needed (🔵), adopt **Mapbox** or **Google Maps**. To keep this easy, hide providers behind an `IMapService`/`IGeocodingService` interface in Application (Strategy pattern, §28) — and keep the **backend map-agnostic**: it only stores/sends `latitude` and `longitude`.

## 16.3 How the frontend consumes the data (no implementation)

- Initial load: `GET /api/orders/{id}/driver-location` → `{ latitude, longitude, timestamp }`.
- Real-time: SignalR `DriverLocationUpdated` → `{ orderId, latitude, longitude, timestamp }`.
- The map component places/moves a **driver marker** at `(latitude, longitude)`, a **destination marker** at the order's delivery coordinates, and may animate between points.
- If no update arrives for e.g. > 30 s, show "Driver location temporarily unavailable".

---

# 17. Redis

## 17.1 Where Redis gives real value

| Use | MVP? | Details |
|---|:-:|---|
| Cache pizzas / categories | 🟢 | Read-heavy, rarely changing. Keys: `pizza:list:{page}:{filter-hash}`, `pizza:{id}`, `category:list`. TTL 10–30 min. |
| Driver latest location | 🟢 | `order:{id}:latest-location` (JSON: lat, lng, ts). TTL ~2 h (or deleted on delivery). |
| SignalR backplane | 🟢 when running ≥ 2 API instances (🔵 for single instance) | Ensures messages reach clients connected to other instances. |
| Rate limiting counters | 🔵 | In-memory limiter is fine for 1 instance; Redis for many. |
| Temporary tracking info | 🟢 (as above) | |
| Frequently requested data (e.g., active order summary) | 🔵 | Add only if measured need. |

## 17.2 What NOT to store permanently in Redis

- Orders, payments, users, passwords, refresh tokens (source of truth is SQL Server).
- Anything that cannot be rebuilt/lost on Redis restart.
- Sensitive PII in plain form.

Redis is a **cache and ephemeral store**; losing it must never lose business data.

## 17.3 Cache invalidation

| Strategy | Use |
|---|---|
| **TTL (time-based)** | Default safety net for everything. |
| **Explicit invalidation on write** | After `Create/Update/DeletePizza/Category` commands succeed, remove `pizza:*` / `category:list` keys (e.g., maintain a "version" key: `pizza:version`; include the version in list keys — bumping the version invalidates all lists without scanning keys). |
| **Cache-aside** | Query handler: try cache → miss → read DB → store in cache. |

💡 **Simplest MVP strategy:** cache `category:list` and `pizza:list` queries with cache-aside + 10 min TTL + invalidate on admin writes; store driver latest location in Redis; add the SignalR backplane only when scaling out. Hide Redis behind `ICacheService` (Application interface) so handlers don't depend on StackExchange.Redis.

---

# 18. Authentication and Authorization

## 18.1 Choice

💡 **ASP.NET Core Identity** (user store, password hashing, role management) **+ JWT bearer tokens** for API/SignalR. Rationale: Identity gives battle-tested password hashing, lockout, and role handling; JWT keeps the API stateless, which suits horizontal scaling and SignalR. A fully custom auth system is discouraged (security risk, more code).

## 18.2 Concepts

| Concept | Details |
|---|---|
| **Access token (JWT)** | Short-lived (💡 10–15 min). Contains claims. Sent in `Authorization: Bearer`. |
| **Refresh token** | Long-lived (💡 7–14 days), random opaque string, **stored hashed** in DB, **rotated** on each use (old one revoked). Used only at `/auth/refresh-token`. |
| **Claims** | `sub`/NameIdentifier (user id), `email`, `role`, `jti`; driver token may also include `driverId` (or resolve it from DB). |
| **Roles** | `Customer`, `Admin`, `Driver`. |
| **Policies** | `CustomerOnly`, `AdminOnly`, `DriverOnly`; resource-based checks in handlers. |
| **Password hashing** | Identity's PBKDF2 hasher (or Argon2/BCrypt if custom); never store/log plain passwords. |
| **Token expiration** | Validate `exp`, `iss`, `aud`, signature; small clock skew (≤ 1 min). |
| **Logout** | Revoke refresh token(s); access token expires naturally (🔵 optional deny-list in Redis for immediate revocation). |
| **Signing key** | From secrets/environment, ≥ 256-bit; (🔵 asymmetric keys/key rotation). |

## 18.3 SignalR authentication

See §13.7 — JWT via `access_token` query string on the hub path, `[Authorize]` on the hub, and server-side authorization on every group join.

## 18.4 Auth flow

```text
Login → (access token, refresh token)
Request → Bearer access token → API validates → handler uses ICurrentUserService
Access token expired (401) → client calls /auth/refresh-token → new pair (old refresh revoked)
Refresh reuse detected → revoke all user's refresh tokens (token theft protection)
```

---

# 19. Notifications

## 19.1 Channels

| Channel | MVP? |
|---|:-:|
| SignalR (in-app, real time) | 🟢 |
| Email | 🔵 |
| Push (FCM/APNs/Web Push) | 🔵 |

## 19.2 Design

Application defines `IRealtimeNotifier` (and later `INotificationSender` strategies). Each channel implements the same contract (Strategy pattern).

## 19.3 How the backend decides to send

The decision is made **in the handler right after a successful state change**, driven by the transition table:

| Event in handler | Recipients | Message |
|---|---|---|
| Order created | Admins | "New order #1234" |
| Pending → Confirmed | Customer | "Order confirmed" |
| Confirmed → Preparing | Customer | "We're preparing your order" |
| Preparing → Ready | Customer (and admins) | "Order ready" |
| Driver assigned | Customer, driver, admins | "Driver Ahmed assigned" |
| Ready → OutForDelivery | Customer | "On the way" |
| OutForDelivery → Delivered | Customer, admins | "Delivered — enjoy!" |
| Cancelled | Customer, admins | "Order cancelled" |

Rule: **no state change → no notification.** Offline users: SignalR messages are lost for disconnected clients, so the frontend must **fetch the current state on connect/reconnect** (`GET /api/orders/{id}`), and 🔵 a `Notification` table/push covers fully-offline users.

---

# 20. Customer Order Tracking Page

## 20.1 Content

```text
Order #1234

Confirmed ✓
Preparing ✓
Ready ✓
Out for Delivery ✓
Delivered

Driver:
Ahmed (phone shown only while delivery is active)

Current Location:
[MAP]

Estimated Arrival:
20 minutes
```

Sections: order summary (items, total, address), **status timeline**, driver card (visible after assignment), live map (visible after `OutForDelivery`; 💡 or after the driver accepts), and ETA.

**ETA:** MVP shows either nothing or a **static estimate** from the restaurant (e.g., 💡 "about 30–45 min"). Calculated ETA (distance/routing) is 🔵 Future.

## 20.2 Data flow

1. Page loads → `GET /api/orders/{id}` (current status, driver info) and `GET /api/orders/{id}/driver-location` (if applicable).
2. Open SignalR connection with JWT → `JoinOrderGroup(orderId)`.
3. On `Order*` events → update timeline; on `DriverLocationUpdated` → move marker.
4. On reconnect → re-join the group and **re-fetch current state** (to catch missed events).

## 20.3 No continuous polling

The frontend must **not** poll the API for each status change. SignalR pushes changes. A single fetch on load/reconnect is enough. (💡 A very slow fallback poll, e.g. every 60 s, is acceptable only when SignalR is disconnected.)

---

# 21. Admin Dashboard

## 21.1 Panels

| Panel | Content |
|---|---|
| New orders | Pending orders with Confirm / Reject buttons |
| Pending | Pending list with age timer |
| Preparing | Orders in kitchen |
| Ready | Orders waiting for a driver → "Assign driver" |
| Active deliveries | OutForDelivery orders with driver + (optional) mini-map |
| Available drivers | Drivers with `IsAvailable = true` and no active delivery |
| Assigned drivers | Driver ↔ order mapping |
| Order details | Items, customer name/phone/address, notes, timeline |
| Status controls | Buttons showing only **allowed next actions** |

## 21.2 Real-time

Admin connects to the Hub and is auto-added to group `admins`. Events: `OrderCreated` (play sound, add card), `OrderOutForDelivery`, `OrderDelivered`, `OrderCancelled`, `DriverAssigned`, `DriverLocationUpdated` (for admin map; subscribe to `order-{id}` only for orders being monitored to avoid flooding). Initial lists loaded via `GET /api/admin/orders?status=...`.

---

# 22. Driver Dashboard

## 22.1 Content

| Item | Details |
|---|---|
| Assigned deliveries | From `GET /api/driver/orders` |
| Customer info needed | Name, phone, address, delivery coordinates, notes (only for **assigned** deliveries) |
| Order details | Items and quantities |
| Delivery status | Assigned / Accepted / InTransit |
| Customer location | Destination marker on map |
| Current GPS | From device geolocation |
| Actions | **Accept**, **Start delivery** (→ `OutForDelivery`), **Complete delivery** |

## 22.2 Sending location

1. After **Accept** and **Start delivery**, the app begins a timer (every **5 s**).
2. Each tick: read GPS → `POST /api/driver/location` with `{latitude, longitude, timestamp}`.
3. Pause/stop on completion. Handle errors: retry silently, drop stale points, show "GPS/connection issue".
4. Driver app also connects to SignalR (group `driver-{driverId}`) to receive new assignments instantly.

---

# 23. Error Handling

## 23.1 Strategy

A **Global Exception Middleware** (WebAPI) catches all exceptions and returns a consistent body (💡 RFC 7807 `ProblemDetails` style plus `traceId` and an `errors` map). Application throws typed exceptions; middleware maps them to status codes.

| Category | Exception (conceptual) | HTTP | Notes |
|---|---|---|---|
| Validation errors | `ValidationException` | 400 | Field → messages map |
| Authentication errors | (JWT middleware) | 401 | Missing/expired/invalid token |
| Authorization errors | `ForbiddenAccessException` | 403 | Role not allowed |
| Not found | `NotFoundException` | 404 | Also used for "not yours" resources |
| Business rule errors | `BusinessRuleException` / `InvalidStatusTransitionException` | 409 (state conflict) or 422 | 💡 Pick one convention and keep it |
| Concurrency conflict | `DbUpdateConcurrencyException` → `ConflictException` | 409 | "Order was modified by someone else" |
| Database errors | `DbUpdateException` | 500 (or 409 for unique violations) | Do not leak SQL details |
| External API errors (map/email) | `ExternalServiceException` | 502/503 | Degrade gracefully |
| Unexpected | any other | 500 | Generic message + `traceId`; full details only in logs |

## 23.2 Standard error body (conceptual)

```text
{
  "success": false,
  "error": { "code": "ORDER_INVALID_TRANSITION", "message": "...", "details": null },
  "errors": { "field": ["msg"] },     // validation only
  "traceId": "..."
}
```

Never return stack traces in production. Always log the exception with the `traceId`.

---

# 24. Validation

**Library:** FluentValidation, executed by the `ValidationBehavior` (§9).

## 24.1 Input vs business rule validation

| | Input validation | Business rule validation |
|---|---|---|
| Question | "Is the request well-formed?" | "Is this action allowed in the current system state?" |
| Needs DB/state? | No (mostly) | Yes |
| Where | FluentValidation validators | Domain entities/handlers |
| Examples | Email format, non-empty, ranges | Order must be Pending to cancel; driver must own delivery |
| Failure | 400 | 409/422/404/403 |

## 24.2 Validators

| Request | Rules |
|---|---|
| **Register** | Email required + valid format; password min length (💡 ≥ 8) with upper/lower/digit; full name required (max length); phone format. Business: email not already registered. |
| **Login** | Email and password required. (Do not reveal which one is wrong.) |
| **Create Pizza** | Name required/max length; price > 0; category id valid; description max length; image URL valid format. Business: category exists; name unique per category (optional). |
| **Create Order** | Delivery address required; coordinates in valid range (if supplied); notes max length. Business: cart not empty; all pizzas exist & available; quantities > 0. |
| **Update Order Status** | Order id required; target status is a defined enum value; reason required when cancelling/rejecting. Business: transition allowed from current status; caller is allowed to make this transition. |
| **Assign Driver** | Order id and driver id required. Business: order is `Ready` and has no delivery; driver exists, active, available, no active delivery. |
| **Update Driver Location** | Latitude in [−90, 90]; longitude in [−180, 180]; timestamp not in the future (small tolerance) and not too old. Business: driver has an active delivery in `Accepted/InTransit`; not out-of-order. |

---

# 25. Logging

## 25.1 What to log

| Area | Level | Details |
|---|---|---|
| Request logging | Information | Method, path, status code, duration, user id (no bodies with secrets, no query-string tokens) |
| Error logging | Error | Exception + `traceId` + request name |
| Business events | Information | "Order {id} status Pending→Confirmed by {adminId}", "Driver {id} assigned to {orderId}" |
| Driver location errors | Warning | Rejected points, no active delivery, out-of-order |
| SignalR connection errors | Warning/Error | Connect/disconnect, group-join denials, send failures |
| Authentication failures | Warning | Failed logins, invalid tokens (with IP; watch for brute force) |

## 25.2 Tools

- **`ILogger<T>`**: built in; use **structured** message templates (`"Order {OrderId} confirmed"`), never string concatenation.
- **Serilog**: structured sinks (console JSON, file, Seq, Elastic). 💡 **Not mandatory for the MVP** — the built-in logger with console output is enough in Docker. Adopt Serilog when you need file/Seq/Elastic sinks, enrichment (`TraceId`, `UserId`), or log-level overrides per namespace. Because handlers log via `ILogger`, switching later is a configuration change.

Never log: passwords, tokens, refresh tokens, full card data, precise personal data without need.

---

# 26. Security

| Area | Requirement |
|---|---|
| **JWT security** | Short-lived access tokens, strong secret/key, validate issuer/audience/lifetime/signature, HTTPS only |
| **Password hashing** | Identity hasher; lockout after repeated failures; min strength rules |
| **Authorization** | Role policies on every endpoint + resource-level checks in handlers; default-deny (`[Authorize]` globally, `[AllowAnonymous]` explicit) |
| **Input validation** | FluentValidation on every command/query with user input |
| **SQL injection** | EF Core parameterized queries; avoid raw SQL concatenation (use parameters if raw SQL is needed) |
| **CORS** | Explicit allow-list of frontend origins (no `*` with credentials); must allow SignalR requirements |
| **Rate limiting** | ASP.NET Core rate limiter: stricter on `/auth/login`, `/auth/register`; per-driver limit on `/driver/location`; general per-IP limit |
| **HTTPS** | Enforce HTTPS + HSTS; TLS terminated at reverse proxy/load balancer |
| **Secrets management** | Never commit secrets; use environment variables / Docker secrets / Key Vault; `.env` only locally and git-ignored |
| **Environment variables** | Connection strings, JWT key, Redis connection, map keys |
| **SignalR security** | `[Authorize]` hub, token via query string on hub path only, server-side group authorization, limit message size, don't log tokens |
| **Prevent access to others' orders** | Filter by `CustomerId == currentUser` in every customer query; return 404 for others' ids |
| **Prevent drivers updating others' deliveries** | Resolve driver id from JWT; require `Delivery.DriverId == currentDriverId` |
| **Validate status transitions** | Domain method is the single source of truth; unit-tested |
| **Protect admin endpoints** | `AdminOnly` policy; 🔵 IP restriction/2FA for admins |
| **Other** | Security headers; no stack traces in prod; dependency scanning in CI; sanitize/limit free-text fields; GPS data is personal data — retain minimally |

---

# 27. Project Structure

```text
PizzaTracking
│
├── PizzaTracking.sln
├── docker-compose.yml
├── .github/workflows/
├── docs/
│
├── PizzaTracking.Domain
│   ├── Entities            (Order, OrderItem, Pizza, Category, Cart, CartItem, Driver, Delivery, RefreshToken...)
│   ├── Enums               (OrderStatus, DeliveryStatus)
│   ├── ValueObjects        (Money, GeoPoint — only if useful)
│   ├── Common              (BaseEntity, auditing)
│   └── Exceptions          (DomainException, InvalidStatusTransitionException)
│
├── PizzaTracking.Application
│   ├── Common
│   │   ├── Interfaces      (IApplicationDbContext, ICurrentUserService, IRealtimeNotifier, ICacheService, ITokenService, IDateTime)
│   │   ├── Behaviors       (Validation, Logging, Performance, Transaction)
│   │   ├── Exceptions      (NotFound, Forbidden, Validation, BusinessRule)
│   │   ├── Models          (Result, PagedResult<T>)
│   │   └── Mappings
│   ├── Features
│   │   ├── Auth            (Commands, Queries, Validators, DTOs)
│   │   ├── Pizzas
│   │   ├── Categories
│   │   ├── Cart
│   │   ├── Orders
│   │   ├── Deliveries
│   │   └── Drivers
│   └── DependencyInjection
│
├── PizzaTracking.Infrastructure
│   ├── Persistence         (AppDbContext, Configurations, Migrations, Seed)
│   ├── Repositories        (only if needed)
│   ├── Identity            (Identity setup, TokenService)
│   ├── Redis               (CacheService, location store)
│   ├── Realtime            (notifier implementation if not in WebAPI)
│   ├── ExternalServices    (map/geocoding adapters, future email/push)
│   └── DependencyInjection
│
├── PizzaTracking.WebAPI
│   ├── Controllers
│   ├── Hubs                (OrderTrackingHub)
│   ├── Realtime            (SignalRRealtimeNotifier)
│   ├── Middleware          (ExceptionHandling, RequestLogging)
│   ├── Services            (CurrentUserService)
│   ├── Extensions          (Swagger, Auth, RateLimiting, HealthChecks)
│   ├── appsettings*.json
│   └── Program.cs
│
└── tests
    ├── PizzaTracking.Domain.UnitTests
    ├── PizzaTracking.Application.UnitTests
    └── PizzaTracking.IntegrationTests
```

> 💡 The brief's sample shows top-level `Commands/Queries/DTOs/Validators` folders. **Feature-based folders** (`Features/Orders/Commands/CreateOrder/...` containing command, handler, validator, DTO together) are recommended instead: everything for a use case sits together, which scales better and makes navigation easy.

| Folder | Purpose |
|---|---|
| Domain/Entities | Core business objects with behavior and invariants |
| Domain/Enums | `OrderStatus`, `DeliveryStatus` |
| Application/Common/Interfaces | Ports that Infrastructure/WebAPI implement |
| Application/Common/Behaviors | MediatR pipeline behaviors |
| Application/Features/* | One folder per business area, each with Commands/Queries/DTOs/Validators |
| Infrastructure/Persistence | EF Core context, mappings, migrations, seeding |
| Infrastructure/Identity | Identity/JWT/refresh-token implementation |
| Infrastructure/Redis | Cache and latest-location store |
| WebAPI/Controllers | Thin HTTP endpoints → `ISender` |
| WebAPI/Hubs | SignalR hubs |
| WebAPI/Middleware | Exception handling, request logging |

---

# 28. Design Patterns

| Pattern | Used? | Where | Where NOT |
|---|:-:|---|---|
| **CQRS** | 🟢 | Every use case split into command/query | No separate read DB / event sourcing in MVP |
| **Mediator (MediatR)** | 🟢 | Controllers/Hubs → handlers | Don't use MediatR for trivial internal calls between services in the same class |
| **Repository** | ⚠️ only if valuable | 💡 **Skip generic repositories.** EF Core `DbContext`/`DbSet` already *is* a repository + unit of work; wrapping it adds little. Use `IApplicationDbContext` in handlers. Add a specific repository only for complex, reused query logic (e.g., `IOrderRepository.GetActiveWithDetails`) | Generic `IRepository<T>` over EF (anti-pattern here) |
| **Unit of Work** | ✅ built-in | `DbContext.SaveChangesAsync` commits all tracked changes atomically | Don't build a custom UoW unless coordinating multiple contexts |
| **Strategy** | 🔵/selective | `IMapService` providers, `INotificationSender` channels (SignalR/email/push), future payment methods and delivery pricing | Don't add strategies "just in case" — introduce when a **second** implementation is real |
| **Observer / Pub-Sub** | 🟢 (conceptual) | SignalR groups: backend publishes events, subscribed clients react; MediatR `INotification` for in-process events | Not a replacement for a message broker (Kafka/RabbitMQ are 🔵) |
| **Factory / Domain methods** | 🟢 light | `Order.Create(...)` ensures valid initial state | |
| **State (light)** | 🟢 | `OrderStatus` transition rules encapsulated in the Order entity (a simple transition map is enough; no heavy State classes) | |
| **Options pattern** | 🟢 | Strongly typed config (JWT, Redis, tracking intervals) | |

---

# 29. SOLID Principles

| Principle | Practical example in this project |
|---|---|
| **S**ingle Responsibility | One handler = one use case. `SignalRRealtimeNotifier` only sends messages. Controllers only translate HTTP ↔ MediatR. Validators only validate input. |
| **O**pen/Closed | Add a new notification channel (email) by adding a new `INotificationSender` implementation without modifying handlers; add a new pipeline behavior without touching handlers. |
| **L**iskov Substitution | Any `ICacheService` implementation (Redis, in-memory for tests/dev) can replace another without breaking handlers; fake `IRealtimeNotifier` in tests. |
| **I**nterface Segregation | Small interfaces: `ICurrentUserService`, `IRealtimeNotifier`, `ICacheService`, `ITokenService` instead of one giant `IInfrastructureService`. Controllers inject `ISender`, not `IMediator`. |
| **D**ependency Inversion | Application defines interfaces; Infrastructure implements them; handlers depend on abstractions, wired in the composition root. |

> ⚠️ Do not create interfaces for everything. An interface is justified when there are multiple implementations, an external dependency to isolate, or a need for test doubles.

---

# 30. Dependency Injection

## 30.1 Registration responsibilities

| Component | Registered in | Notes |
|---|---|---|
| MediatR, behaviors, validators | `Application.AddApplication()` | Scan the assembly |
| DbContext (`AppDbContext` + `IApplicationDbContext`) | `Infrastructure.AddInfrastructure()` | |
| Repositories (if any) | Infrastructure | |
| Redis (`IConnectionMultiplexer`, `ICacheService`) | Infrastructure | |
| Identity, `ITokenService` | Infrastructure | |
| `IRealtimeNotifier` implementation | WebAPI/Infrastructure | Uses `IHubContext<OrderTrackingHub>` |
| `IMapService` | Infrastructure | Only if backend uses map APIs |
| `ICurrentUserService` | WebAPI | Reads `HttpContext.User` |
| Authentication/Authorization/SignalR/Swagger/CORS/RateLimiter/HealthChecks | WebAPI `Program.cs` extensions | |

## 30.2 Lifetimes (recommended)

| Lifetime | Meaning | Use for |
|---|---|---|
| **Transient** | New instance every time | Lightweight, stateless: validators, handlers (MediatR registers handlers transient by default), mappers |
| **Scoped** | One instance per HTTP request | `DbContext`, `ICurrentUserService`, `ITokenService`, notifier wrapper, cache service wrapper, repositories |
| **Singleton** | One for the app lifetime | `IConnectionMultiplexer` (Redis – must be a single shared multiplexer), `HttpClient` factories, configuration/options, in-memory rate-limit state, clock/`IDateTime` |

Golden rules: a Singleton must **not** capture a Scoped service (captive dependency); `DbContext` is never Singleton; `IHubContext<T>` is Singleton-safe and can be injected into Scoped services.

---

# 31. Database Transactions

## 31.1 When needed

| Operation | Why a transaction |
|---|---|
| **Create Order** | Insert `Order` + `OrderItems`, compute total, clear cart, (decrement stock if applicable) must all succeed or none. |
| **Assign Driver** | Create `Delivery` + mark driver busy together. |
| **Complete Delivery** | Update delivery + order + free driver together. |
| **Refresh token rotation** | Revoke old + insert new atomically. |

```text
Create Order
    ↓
Create Order + OrderItems (snapshot prices)
    ↓
Calculate Total
    ↓
Update Stock if applicable (🔵; no stock tracking in MVP)
    ↓
Clear cart
    ↓
Commit
    ↓ (after commit)
Send notifications
```

## 31.2 MediatR + EF Core

- **Simple case:** all changes made on the same scoped `DbContext` and persisted by **one** `SaveChangesAsync()` call → EF wraps it in a single transaction automatically. 💡 This covers almost every MVP handler.
- **Explicit case:** if a handler needs multiple `SaveChanges` calls or raw SQL, use a `TransactionBehavior` (begin → `next()` → commit / rollback on exception) for **commands only**.
- **Important:** send SignalR/email notifications **after commit** so subscribers never see uncommitted/rolled-back data.
- Retry strategy: `EnableRetryOnFailure` for transient SQL errors (note: explicit user transactions then need the execution-strategy pattern).

---

# 32. Concurrency

| Scenario | Risk | Solution |
|---|---|---|
| **Two admins update the same order** | Lost update / invalid double transition | `RowVersion` **concurrency token** on `Order`; the second save throws `DbUpdateConcurrencyException` → 409 "Order changed, refresh". Transition validation re-checks the current status. |
| **Two users buy the last pizza** | Overselling | MVP has **no stock tracking** (pizzas are made to order; use `IsAvailable` flag). If stock is added (🔵): `RowVersion` on `Pizza`/`StockQuantity` with conditional update (`UPDATE ... WHERE Stock >= qty`) inside a transaction. |
| **Driver accepts two deliveries** | Driver double-booked | Domain check + **filtered unique index** on `Delivery(DriverId)` for non-terminal statuses; unique `Delivery.OrderId`. DB constraint is the final safety net. |
| **Two admins assign different drivers to the same order** | Duplicate delivery | Unique index on `Delivery.OrderId` + concurrency token on `Order`. |
| **Multiple location updates arrive quickly / out of order** | Marker jumps backwards | Compare timestamps; ignore older than last accepted; Redis `SET` is last-write-wins; client discards out-of-order messages. |
| **Double submit (user clicks "Place order" twice)** | Duplicate orders | **Idempotency**: client sends `Idempotency-Key` header; store key+result (Redis, TTL) and return the same response on repeat. Also the cart is cleared in the same transaction, so the second request finds an empty cart → rejected. |
| **Customer cancels while admin confirms** | Race | `RowVersion` on `Order`: only one wins; loser gets 409. |

---

# 33. Testing Strategy

## 33.1 Unit tests (xUnit, 🟢)

| Target | Examples |
|---|---|
| Order status rules | All valid/invalid transitions from §5.4 (data-driven tests) |
| Order total calculation | Multiple items, quantities, price snapshot |
| Validators | Each FluentValidation rule |
| Command handlers | Use mocks/fakes for `IApplicationDbContext` (or EF InMemory/SQLite), `IRealtimeNotifier`, `ICurrentUserService`; assert state changes and notifier calls |
| Query handlers | Filtering, paging, projection |
| Business rules | Customer can cancel only Pending; driver only own delivery; driver can't take two deliveries |
| Behaviors | Validation behavior short-circuits on errors |

## 33.2 Integration tests (🟢 core, 🔵 broader)

| Area | Approach |
|---|---|
| Database | Testcontainers SQL Server (preferred over InMemory because of constraints/indexes/concurrency) |
| API endpoints | `WebApplicationFactory<Program>` |
| Authentication | Real JWT flow: register/login/refresh; role-protected endpoints return 401/403 correctly |
| Redis | Testcontainers Redis: cache hit/miss/invalidations |
| SignalR | `HubConnection` against the test server: join group allowed/denied, receive events (practical for a few critical scenarios) |
| Concurrency | Simulate two simultaneous updates and assert 409 |

## 33.3 End-to-end scenario (🔵 automate after MVP; run manually/with an API-level test earlier)

```text
Customer creates order
        ↓
Admin receives order (SignalR OrderCreated)
        ↓
Admin confirms
        ↓
Admin prepares
        ↓
Admin marks ready
        ↓
Driver assigned
        ↓
Driver starts delivery (accepts, then OutForDelivery)
        ↓
Driver sends location
        ↓
Customer receives location (DriverLocationUpdated)
        ↓
Driver completes delivery
        ↓
Customer receives delivered event
```

Test pyramid: many unit tests, fewer integration tests, very few E2E tests.

---

# 34. Docker

## 34.1 Containers

| Container | Purpose |
|---|---|
| `webapi` | ASP.NET Core API + SignalR |
| `sqlserver` | SQL Server database |
| `redis` | Cache / location / backplane |
| `frontend` (🔵 later) | React/mobile web build served by nginx |

## 34.2 What each artifact should contain (documentation only)

**Dockerfile (WebAPI)**
- **Multi-stage build**: SDK image to restore/build/publish → small ASP.NET runtime image to run.
- Copy project files first and restore (layer caching), then copy the rest.
- Run as **non-root** user; expose the HTTP port; `HEALTHCHECK` hitting `/health`; set `ASPNETCORE_URLS`.
- Add `.dockerignore` (bin, obj, .git, tests, secrets).

**docker-compose**
- Services: `webapi`, `sqlserver`, `redis` (+ `frontend` later).
- `webapi` `depends_on` the others with **health-check conditions** (SQL Server takes time to start).
- **Environment variables**: `ConnectionStrings__Default`, `Redis__ConnectionString`, `Jwt__Key/Issuer/Audience`, `ASPNETCORE_ENVIRONMENT`, `SA_PASSWORD`, `ACCEPT_EULA`. Load from an `.env` file (git-ignored); never hardcode real secrets.
- **Networking**: one user-defined bridge network; services reach each other by service name (e.g., host `sqlserver`, `redis`); expose only the API port (and DB/Redis ports only in dev).
- **Volumes**: named volume for SQL Server data (`/var/opt/mssql`) → database persistence. Redis: persistence **optional** (AOF/RDB volume) because Redis data is rebuildable; enable only if you want the location cache to survive restarts.
- Database migrations: run at startup in dev; 💡 run as a separate step/job in production.

---

# 35. CI/CD

Tool: **GitHub Actions**.

## 35.1 Pipeline

```text
Push / Pull Request
 ↓
Restore
 ↓
Build
 ↓
Unit Tests
 ↓
Integration Tests (Testcontainers / service containers)
 ↓
Docker Build
 ↓
Push Docker Image (registry: GHCR / Docker Hub)
 ↓
Deploy (staging → production)
```

## 35.2 Concepts

| Term | Meaning here |
|---|---|
| **CI** (Continuous Integration) | On every push/PR: restore, build, test (+ optional lint/security scan). Blocks merging on failure. 🟢 MVP |
| **CD** (Continuous Delivery/Deployment) | Build image, push it, deploy automatically (staging) and with approval (production). 🟢 basic / 🔵 advanced |
| **Environment variables** | Non-secret config per environment (URLs, log levels). |
| **Secrets** | GitHub Actions encrypted secrets / environment secrets: registry credentials, deploy keys, JWT key, DB password. Never echo them. |
| **Docker image** | Tagged with commit SHA (+ `latest`/semver); immutable; same image promoted across environments. |
| **Deployment environment** | `staging` (auto-deploy from `main`), `production` (manual approval, tag/release). |

Additional (🔵): dependency/vulnerability scanning, code coverage gate, migration step, smoke test after deploy, automatic rollback.

---

# 36. Deployment Architecture

## 36.1 Single instance (MVP)

```text
                    Internet
                       |
                  Reverse Proxy (nginx / Caddy / cloud gateway, TLS)
                       |
                  ASP.NET Core API (+ SignalR)
                       |
          ┌────────────┴────────────┐
          |                         |
      SQL Server                  Redis
          |
       Database (volume)
```

## 36.2 Scaled out

```text
             Load Balancer
                  |
        ┌─────────┴─────────┐
        |                   |
     API #1              API #2
        |                   |
        └─────────┬─────────┘
                  |
                Redis  (cache + SignalR backplane)
                  |
               Database
```

## 36.3 Redis in a distributed environment

- **Shared cache** — all instances see the same cached pizza lists and latest locations.
- **SignalR backplane** — a message sent by API #1 (e.g., driver location) is forwarded to clients connected to API #2.
- **Shared rate limiting / idempotency keys** (🔵).

## 36.4 SignalR scaling considerations

- Needs a **backplane** (Redis) or a managed service (Azure SignalR Service 🔵) when > 1 instance.
- **Sticky sessions** are required if WebSockets are not the only transport (Long Polling/SSE fallback needs the same server for the whole session); with WebSockets only (`SkipNegotiation`), stickiness is not required.
- Reverse proxy must allow **WebSocket upgrade** and long idle timeouts.
- Connection counts consume memory per instance — monitor them (§47).
- Handlers stay stateless: group membership lives in each instance's connections but the backplane makes group sends global.

---

# 37. Real-Time Architecture

```text
                    Customer
                       |
                       | SignalR (WebSocket)
                       ↓
               OrderTrackingHub
                       ↑
                       |
              IRealtimeNotifier (Notification Service)
                       ↑
                       |
                    MediatR
                       ↑
                       |
              Command / Handler
                       ↑
                       |
               ASP.NET Core API  ◄── HTTP (Admin / Driver / Customer)
                       |
                 ┌─────┴─────┐
                 ↓           ↓
               Redis      SQL Server
```

**In simple language:** Someone (admin or driver) calls a normal REST endpoint. The controller hands a **command** to MediatR. The **handler** checks the rules, saves to SQL Server (and Redis for the fast latest location), and then asks the **notification service** to announce the change. The notification service uses SignalR to push the event to everyone subscribed to that order's group — the customer's screen updates instantly without asking.

---

# 38. Complete Order Example

**Customer orders:** `2 × Margherita` and `1 × Pepperoni`.

| # | Step | What happens |
|---|---|---|
| 1 | Customer adds items to cart | `POST /api/cart/items` ×2 → `Cart`/`CartItem` rows. |
| 2 | Customer places order | `POST /api/orders` with address → `CreateOrderCommand`. |
| 3 | Validation | FluentValidation: address present, coordinates valid. |
| 4 | `CreateOrderCommandHandler` | Loads the cart; checks pizzas exist and `IsAvailable`; calculates total **server-side** from current prices (e.g., 2×8.00 + 1×9.50 = 25.50); snapshots names/prices into `OrderItem`. |
| 5 | Save | One transaction: insert `Order (Pending)` + `OrderItems`, clear cart. Returns order id/number. |
| 6 | `OrderCreated` event | After commit, notifier sends to group `admins`. |
| 7 | Restaurant receives notification | Admin dashboard shows a new card (sound/badge). Customer's page connects and joins `order-{id}`. |
| 8 | Admin confirms | `PUT /api/admin/orders/{id}/status` → `UpdateOrderStatusCommand(Confirmed)`: validates `Pending→Confirmed`, sets `ConfirmedAt`, saves with concurrency token. |
| 9 | SignalR | `OrderConfirmed` → group `order-{id}`. Customer sees **Confirmed ✓**. |
| 10 | Admin sets Preparing | Same flow → `OrderPreparing` → **Preparing ✓**. |
| 11 | Admin sets Ready | → `OrderReady` → **Ready ✓**. Order now eligible for assignment. |
| 12 | Admin assigns driver | `POST /api/admin/orders/{id}/assign-driver` → `AssignDriverCommand`: order is `Ready`, driver available & has no active delivery; creates `Delivery(Assigned)`, marks driver busy (one transaction). |
| 13 | Driver receives delivery | `DriverAssigned` → `driver-{driverId}` (driver app shows new job), `order-{id}` (customer sees driver name), `admins`. |
| 14 | Driver accepts | `POST /api/driver/orders/{id}/accept` → `AcceptDeliveryCommand`: delivery `Accepted`. |
| 15 | Driver starts delivery | `PUT /api/driver/orders/{id}/status` (`OutForDelivery`): validates `Ready→OutForDelivery`; delivery `InTransit`; `OrderOutForDelivery` event → customer sees **Out for Delivery ✓** and the map becomes visible. |
| 16 | Driver sends GPS | Every 5 s `POST /api/driver/location` → `UpdateDriverLocationCommand`: driver id from JWT; active delivery found; Redis latest updated; DB throttled. |
| 17 | Customer map updates | `DriverLocationUpdated` → `order-{id}` → marker moves. |
| 18 | Driver delivers | `POST /api/driver/orders/{id}/complete` → `CompleteDeliveryCommand`: `OutForDelivery→Delivered`; delivery `Completed`; driver freed; final location persisted; Redis key removed. |
| 19 | Delivered | `OrderDelivered` → customer sees **Delivered**, tracking stops, order moves to history. |

Failure notes: if the admin tries `Pending→Ready`, the domain rejects with 409; if the customer tries to cancel after step 8, the API returns a business-rule error.

---

# 39. MVP vs Future Features

## 39.1 MVP 🟢

Authentication · Roles · Pizza management · Categories · Cart · Orders · Admin order management · Driver assignment · Order status workflow · SignalR · Basic driver location (latest only, 5 s) · Basic map integration (marker) · Redis caching (+ latest location) · CQRS · MediatR · FluentValidation · JWT (+ refresh) · Docker/Compose · Unit tests (+ key integration tests) · CI pipeline · Swagger · Health checks · Global exception handling · Cash on delivery.

## 39.2 Future 🔵 (and why they wait)

| Feature | Why not in v1 |
|---|---|
| Online payments | Compliance (PCI), provider integration, refunds/webhooks — large scope; COD proves the core flow first |
| Coupons / promotions | Pricing complexity; needs business rules from the restaurant |
| Reviews / ratings | Not needed to deliver and track an order |
| Advanced routing / ETA | Requires paid routing API, traffic data; static estimate is enough initially |
| Push notifications | Needs mobile apps/service workers, device token management |
| Email notifications | Needs SMTP/provider and templates; SignalR covers real time |
| Multiple restaurants | Changes the data model (tenant/restaurant id everywhere) |
| Advanced analytics | Needs data volume and requirements first |
| Driver performance tracking | Needs location history and metrics definitions |
| Geofencing (auto "arrived") | Requires location history/geo math; manual completion works |
| Microservices | Adds distributed-system complexity with no scaling need yet; a modular monolith is simpler |
| Event bus / Kafka / RabbitMQ | Only valuable once there are multiple independent consumers/services |
| Kubernetes | Docker Compose or a PaaS handles early load |
| Full observability (tracing/metrics dashboards) | Logs + health checks suffice initially |
| Driver reassignment, order modification, scheduled orders | Extra state complexity |
| Location history/replay | Storage cost; not required to show a live marker |

---

# 40. Development Phases

| Phase | Goal | Implement | Depends on | Test before moving on |
|---|---|---|---|---|
| **1. Setup & Clean Architecture** | Solid skeleton | Solution, 4 projects, references, folder structure, base classes, Swagger, config, git, test projects | — | Solution builds; dependency rule respected (Domain references nothing) |
| **2. Database & EF Core** | Persistence | Entities, `DbContext`, Fluent configurations, indexes, initial migration, seeding (roles, categories, admin) | 1 | Migration applies; seed works; relationships/constraints verified |
| **3. Authentication & authorization** | Secure access | Identity, register/login, JWT, refresh tokens, logout, roles, policies | 2 | Unit + integration tests: login, role access 401/403, refresh rotation |
| **4. Pizza & category management** | Catalog | CRUD, search/filter, paging | 3 | Admin-only writes; anonymous reads; paging correct |
| **5. Cart** | Basket | Add/update/remove/clear, total calculation | 4 | Quantity rules, unique item per cart, totals correct, user isolation |
| **6. Orders** | Place orders | Create order from cart, snapshot items, get orders, get active, cancel (Pending) | 5 | Server-side total; transaction rolls back on failure; user sees only own orders |
| **7. CQRS + MediatR** | Consistent use case structure | Convert/organize all use cases as commands/queries; behaviors (logging/validation/performance); (do this from Phase 3 onward in practice — don't write controllers with logic first) | 3–6 | All endpoints go through MediatR; behaviors run in order |
| **8. Validation** | Reliable input | FluentValidation for all requests, error mapping, global exception middleware | 7 | Invalid input returns consistent 400 body |
| **9. Admin order management** | Restaurant control | Admin order list/detail/filter, confirm/reject | 6, 8 | Only Admin; filters/paging work |
| **10. Driver management** | Drivers exist | Driver profiles, availability, admin driver endpoints, driver "my orders" | 3, 9 | Driver sees only own deliveries |
| **11. Order status workflow** | Correct lifecycle | Transition rules in domain, `UpdateOrderStatus`, assign driver, accept, start, complete, concurrency token, unique indexes | 9, 10 | Exhaustive transition tests; concurrency conflict test; double-assignment blocked |
| **12. SignalR** | Real-time channel | Hub, JWT auth for hub, groups, `IRealtimeNotifier`, status events | 11 | Auth required; cross-customer join denied; events received by correct groups |
| **13. Driver location tracking** | Live location | `UpdateDriverLocationCommand`, validation, latest location store, throttled persistence, `DriverLocationUpdated` | 12 | Only own active delivery; out-of-order ignored; rate limit works |
| **14. Map integration** | Visible tracking | Document/support lat-lng contract; frontend marker; optional geocoding adapter | 13 | Marker updates from events and initial fetch |
| **15. Redis** | Performance & scale | `ICacheService`, cache pizzas/categories + invalidation, latest-location in Redis, optional backplane | 4, 13 | Cache hit/miss/invalidation tests; app works if Redis is down (graceful fallback to DB) |
| **16. Notifications** | Complete notification coverage | All events in §19; (optional) Notification table | 12 | Every transition triggers the correct event once |
| **17. Testing** | Confidence | Fill unit gaps, integration suite (Testcontainers), SignalR tests, E2E scenario | all | Green suite; critical flows covered |
| **18. Docker** | Reproducible environment | Dockerfile, compose, env files, volumes, health checks | 17 | `compose up` brings the full system; data persists after restart |
| **19. CI/CD** | Automation | GitHub Actions: build/test/docker/push/deploy | 18 | Pipeline green on PR; image published; staging deploy works |
| **20. Production deployment** | Go live | Reverse proxy + TLS, secrets, migrations strategy, monitoring/health checks, backups | 19 | Smoke tests in production; WebSocket works through proxy; backup/restore verified |

---

# 41. Technology Stack

| Technology | Purpose | Why |
|---|---|---|
| C# (.NET LTS) | Language | Strong typing, mature ecosystem, great async support |
| ASP.NET Core Web API | Backend API | High-performance, built-in DI/auth/SignalR/health checks |
| EF Core | ORM | Productive, LINQ, migrations, concurrency tokens |
| SQL Server | Database | Relational integrity for orders; transactions; team-familiar with .NET |
| ASP.NET Core Identity | User/role/password management | Avoid custom, error-prone auth |
| MediatR | CQRS / mediator | One handler per use case; pipeline behaviors; decoupling |
| FluentValidation | Validation | Readable, testable rule sets; integrates via pipeline |
| SignalR | Real-time communication | Native to ASP.NET Core; groups, auth, fallback transports, Redis backplane |
| Redis | Caching / ephemeral state / SignalR backplane | Fast shared state across instances |
| JWT | Authentication | Stateless, works for REST + SignalR + mobile |
| Docker / Docker Compose | Containerization / local infra | Reproducible environments |
| GitHub Actions | CI/CD | Integrated with the repo; marketplace actions |
| xUnit (+ Moq/NSubstitute, FluentAssertions, Testcontainers) | Testing | Standard .NET testing stack |
| Map provider (OSM + Leaflet for MVP) | Driver tracking display | Free, simple; swappable |
| Swagger/OpenAPI | API docs | Interactive docs and contract for frontend |
| Serilog 🔵 | Structured logging | When richer sinks are needed |
| OpenTelemetry/Prometheus/Grafana 🔵 | Observability | Metrics/tracing in production |
| Nginx/Caddy | Reverse proxy | TLS termination, WebSocket proxying |

---

# 42. Important Business Rules

## 42.1 Order
1. An order must contain **at least one** item.
2. Every item must reference an existing, available pizza with quantity ≥ 1 (💡 max e.g. 20 per line).
3. **Total is always calculated server-side**; client-supplied prices/totals are ignored.
4. Prices and pizza names are **snapshotted** at order time.
5. An order's items cannot be modified after creation (MVP: no editing; customer cancels and re-orders while `Pending`).
6. Customer can cancel **only their own** order and **only while `Pending`**; after the restaurant confirms, the customer cannot cancel (💡 policy; adjust per business).
7. Status transitions must follow §5.4; no skipping, no going back; `Delivered` and `Cancelled` are terminal.
8. A cancellation requires a reason when performed by an admin (reject).
9. Orders are never hard-deleted.

## 42.2 Cart
10. One cart per customer; same pizza merges into one line.
11. Cart is cleared after a successful order.

## 42.3 Admin
12. Only Admin can create/update/delete pizzas and categories.
13. Only Admin can confirm/reject orders and move them to Preparing/Ready.
14. **Only Admin can assign drivers**, and only for orders in `Ready` without an existing delivery.
15. Only an active, available driver with **no active delivery** can be assigned.

## 42.4 Driver
16. A driver can only act on deliveries **assigned to them**.
17. A driver can have **at most one active delivery** (enforced in code and by a DB constraint).
18. A driver can only perform `Ready → OutForDelivery` (after accepting) and `OutForDelivery → Delivered`.
19. Location updates are accepted only for the driver's **active** delivery (`Accepted/InTransit`).
20. **Only the driver themself** can send their location (identity from JWT).
21. Stale/out-of-order location points are ignored.

## 42.5 Customer visibility
22. A customer can see the driver's location **only for their own order** and **only while the delivery is active**.
23. Driver contact info is shown to the customer only while the delivery is active.

## 42.6 System
24. All times stored in **UTC**.
25. Notifications are sent **after** successful persistence.
26. Catalog deletes are soft deletes so historical orders remain valid.

---

# 43. API Response Design

## 43.1 Strategy

💡 Use **plain, resource-shaped successful responses** with correct HTTP status codes (200/201/204) for simplicity, and a **standard error format** (§23). A uniform `{ success, data, error }` envelope is acceptable if the frontend team prefers it — pick **one** style for the whole API.

| Case | Status | Body (conceptual) |
|---|---|---|
| Success (single) | 200/201 | `{ "data": { ... } }` or the object itself |
| Success (no content) | 204 | empty |
| Success (list, paged) | 200 | paged structure below |
| Validation error | 400 | `{ "success": false, "error": {...}, "errors": { "field": ["msg"] }, "traceId": "..." }` |
| Unauthorized / Forbidden | 401 / 403 | standard error body |
| Not found | 404 | standard error body |
| Business rule violation | 409/422 | standard error body with `code` |
| Server error | 500 | generic message + `traceId` |

## 43.2 Paged response

```text
{
  "pageNumber": 1,
  "pageSize": 20,
  "totalCount": 134,
  "totalPages": 7,
  "hasPreviousPage": false,
  "hasNextPage": true,
  "items": [ ... ]
}
```

Use `Location` header on 201 responses. Use ISO-8601 UTC timestamps and camelCase JSON. Enums serialized as strings (e.g., `"OutForDelivery"`).

---

# 44. Pagination, Filtering and Searching

## 44.1 Pagination (offset-based, MVP)

Query params: `pageNumber` (default 1) and `pageSize` (default 20, **max 50/100 enforced server-side**). Always apply a deterministic **ORDER BY** before `Skip/Take`. Count via a separate `CountAsync` (or window function). 🔵 Cursor/keyset pagination for very large order histories.

| Resource | Default sort | Filters |
|---|---|---|
| **Pizzas** | Name asc | `search` (name/description contains), `categoryId`, `isAvailable`, (🔵 price range) |
| **Orders (customer)** | CreatedAt desc | `status`, `fromDate`, `toDate` |
| **Orders (admin)** | CreatedAt desc | `status`, `fromDate`, `toDate`, `search` (order number, customer name/phone) |
| **Users** (admin 🔵) | Name asc | `role`, `search` |
| **Drivers** (admin) | Name asc | `isAvailable`, `search` |

## 44.2 Filtering/searching rules

- Filters are optional and combinable (AND).
- `status` accepts a single status or comma-separated list (e.g., active = `Pending,Confirmed,Preparing,Ready,OutForDelivery`).
- Dates are UTC; `toDate` inclusive of the full day.
- Search is a simple `LIKE`/contains in MVP (🔵 SQL Server full-text or external search later); trim/limit search length.
- Add DB indexes matching the main filters (`Order(Status, CreatedAt)`, `Pizza(CategoryId)`, `Pizza(Name)`).

---

# 45. API Documentation

Use **Swagger/OpenAPI** (Swashbuckle or built-in OpenAPI).

| Topic | Guidance |
|---|---|
| **Endpoint documentation** | XML comments/summary attributes; group by tag (Auth, Pizzas, Categories, Cart, Orders, Admin, Driver). |
| **Request models** | Documented DTO/command fields with validation constraints (required, min/max) reflected in the schema. |
| **Response models** | `[ProducesResponseType]` for every success and error status (200/201/204/400/401/403/404/409). |
| **Authentication** | `Bearer` security scheme with an **Authorize** button (paste access token); mark protected endpoints. |
| **JWT Bearer configuration** | Define the `http`/`bearer` scheme with `bearerFormat: JWT`; apply a global requirement and allow-anonymous endpoints to opt out. |
| **Error responses** | Reference the standard error schema (§23) for 4xx/5xx. |
| **SignalR** | Swagger cannot describe hubs — document hub URL, auth method, client methods and server events in this document/README (or AsyncAPI 🔵). |
| **Environment** | Enable Swagger UI in Development/Staging; restrict or disable in Production. |
| **Versioning** | 🔵 `Asp.Versioning` when breaking changes appear. |

---

# 46. Performance Considerations

> Measure first; do not optimize prematurely.

| Topic | Guidance |
|---|---|
| **Database indexing** | Index FKs and the filter/sort columns listed in §44; unique indexes for constraints; check query plans for slow endpoints |
| **Pagination** | Always paginate lists; enforce max page size |
| **`AsNoTracking`** | On all queries (reads) |
| **Redis caching** | Catalog lists and latest location (§17) |
| **Avoid N+1** | Use projection/`Include` deliberately; verify generated SQL; use `AsSplitQuery` for large graphs |
| **Projection** | `Select` into DTOs; don't load entire entity graphs for list views |
| **Async** | `async/await` + `CancellationToken` end-to-end; never `.Result`/`.Wait()` |
| **SignalR connection management** | One connection per client page; close on leave; send small payloads; groups instead of per-connection loops; keep-alive/timeouts tuned; Redis backplane for scale |
| **Location update frequency** | 5 s default (§15.3) |
| **Avoid unnecessary writes** | Redis for latest location; throttled DB persistence; ignore tiny movements (§15.4) |
| **Other** | Response compression, EF compiled queries only if profiling shows need, keep handlers' DB round-trips low, connection pooling (default), HTTP/2 |

---

# 47. Observability

| Area | What | MVP / Future |
|---|---|---|
| **Logs** | Structured logs to console (Docker captures them); correlation/trace id on every log line | 🟢 `ILogger` · Serilog 🔵 (central: Seq/Elastic/Loki) |
| **Health checks** | `/health` (liveness) and `/health/ready` (readiness) | 🟢 |
| **Metrics** | Request rate, latency, error rate, active SignalR connections, location-updates/sec, orders/min, cache hit ratio | 🔵 (OpenTelemetry → Prometheus → Grafana) |
| **Tracing** | End-to-end request tracing across API → DB → Redis | 🔵 (OpenTelemetry) |
| **Database monitoring** | Slow query logs, connection counts, deadlocks, storage | 🔵 (SQL Server tooling/Query Store, cloud monitoring) |
| **Redis monitoring** | Memory, hit/miss, evictions, latency, connected clients | 🔵 (`INFO`, Redis exporter) |
| **SignalR connection monitoring** | Connected clients, connect/disconnect rate, send failures, backplane health | 🔵 (custom metrics; basic connect/disconnect logging in 🟢 MVP) |
| **Alerting** | API down, error spike, DB/Redis unreachable | 🔵 |

---

# 48. Health Checks

| Check | What it verifies | Type |
|---|---|---|
| **API** | App is running/responding (`/health/live`) | Liveness |
| **Database** | Can open a connection / simple query to SQL Server | Readiness |
| **Redis** | `PING` responds | Readiness (💡 degraded—not fatal—if cache is optional) |
| **External map provider** | Reachability of geocoding/routing API (only if backend uses one) | Readiness (degraded) 🔵 |

**Why they matter**
- **Docker:** `HEALTHCHECK` / compose `depends_on: condition: service_healthy` start dependencies in order and restart unhealthy containers.
- **Load balancers/reverse proxies:** only route traffic to instances reporting ready.
- **Kubernetes:** liveness probe restarts hung pods; readiness probe removes a pod from the Service until dependencies are ready; startup probe covers slow starts (migrations).
- **Operations:** a quick status endpoint for monitoring/alerting. Do not expose sensitive details publicly (restrict the detailed report).

---

# 49. Kubernetes — Future Deployment 🔵

| Concept | Role for this system |
|---|---|
| **Pod** | Smallest unit; runs one API container instance |
| **Deployment** | Declares desired number of API replicas, handles rolling updates and rollbacks |
| **Service** | Stable internal address/load balancing across API pods |
| **Ingress** | Entry point: TLS, host/path routing, WebSocket support (annotations for timeouts/upgrade) |
| **ConfigMap** | Non-secret config (log level, URLs, tracking interval) |
| **Secret** | JWT key, connection strings, registry credentials |
| **Horizontal Pod Autoscaler (HPA)** | Adds/removes API pods based on CPU/memory or custom metrics (e.g., active connections) |

**Running multiple API instances:** the Deployment runs N replicas of the same image; the Service/Ingress load-balances; all pods share SQL Server (managed DB, ideally outside the cluster) and Redis (managed or StatefulSet) so the **SignalR Redis backplane** makes events reach all clients regardless of which pod they connected to. Pods stay **stateless** (no local state), use readiness/liveness probes (§48), and apply rolling updates with graceful shutdown (let SignalR clients reconnect). Run EF migrations as a one-off Job. No manifests are provided in this document.

---

# 50. Final Architecture Diagram

```text
                    Customer                                Admin                 Driver
                       |                                       |                     |
                 React / Mobile                          Web dashboard         Mobile/Web app
                       |                                       |                     |
                       └────────────────┬──────────────────────┴─────────────────────┘
                                        ↓  HTTPS (REST) + WSS (SignalR)
                               Reverse Proxy / Load Balancer
                                        ↓
                                 ASP.NET Core API
                                        |
        ┌───────────────────────────────┼───────────────────────────────┐
        |                               |                               |
      MediatR                        SignalR                         Auth
        |                          (OrderTrackingHub)              (JWT + Roles)
   Pipeline Behaviors                   ↑
   (validation/logging)                 |
        |                       IRealtimeNotifier
      CQRS                              ↑
 Commands / Queries                     |
        |                               |
     Handlers ───────────────────────────┘
        |
   Application (rules, DTOs, interfaces)
        |
   Domain (entities, status rules)
        |
   Infrastructure (EF Core, Redis, Identity/JWT, SignalR notifier, map adapters)
        /              \
 SQL Server           Redis
 (source of truth)    (cache, latest driver location, SignalR backplane)

Driver GPS flow:
Driver → GPS → POST /api/driver/location → MediatR → UpdateDriverLocationCommand → Handler
       → Redis (latest) [+ throttled SQL] → IRealtimeNotifier → SignalR → group order-{id} → Customer Map
```

**Explanation:** Clients talk to the API through HTTPS for actions and queries, and keep a WebSocket to the hub for pushes. The API pipeline authenticates via JWT, MediatR routes each request through behaviors to a single handler, the handler uses Domain rules and Application interfaces, Infrastructure persists to SQL Server and Redis, and after a successful commit the handler uses the notifier to push the relevant event to SignalR groups. Dependencies point inward (WebAPI/Infrastructure → Application → Domain).

**Relationships between key technologies**

| Pair | Relationship |
|---|---|
| Clean Architecture ↔ CQRS | Use cases live in Application as commands/queries; Domain stays pure |
| CQRS ↔ MediatR | MediatR is the in-process dispatcher for commands/queries |
| MediatR ↔ EF Core | Handlers use `IApplicationDbContext`; one `SaveChanges` = one transaction |
| MediatR ↔ SignalR | Handlers call `IRealtimeNotifier`; its SignalR implementation uses `IHubContext` — no direct coupling |
| SignalR ↔ Redis | Redis backplane enables multi-instance real-time delivery; Redis also stores latest locations |
| JWT ↔ SignalR | Token passed in query string for the hub; same validation as REST |
| Docker ↔ CI/CD | CI builds/tests and produces the Docker image; CD deploys that image |
| JWT ↔ Authorization | Claims/roles drive policies; handlers enforce resource ownership |

---

# 51. Final Developer Checklist

## Architecture
- [ ] Clean Architecture (dependency rule verified)
- [ ] CQRS (commands/queries separated)
- [ ] MediatR (+ behaviors)
- [ ] SOLID (without over-engineering)
- [ ] Dependency Injection (correct lifetimes)

## Backend
- [ ] ASP.NET Core Web API
- [ ] EF Core (configurations, indexes, concurrency tokens)
- [ ] SQL Server
- [ ] FluentValidation
- [ ] JWT (+ refresh token rotation)
- [ ] SignalR (auth, groups, events)
- [ ] Redis (cache, latest location)
- [ ] Global exception middleware
- [ ] Swagger with JWT

## Features
- [ ] Authentication
- [ ] Roles
- [ ] Pizza management
- [ ] Categories
- [ ] Cart
- [ ] Orders
- [ ] Admin
- [ ] Driver
- [ ] Delivery
- [ ] Location tracking
- [ ] Notifications

## Security
- [ ] Resource ownership checks (customer/driver)
- [ ] Status transition validation
- [ ] Rate limiting, CORS allow-list, HTTPS
- [ ] Secrets outside source control

## Testing
- [ ] Unit Tests
- [ ] Integration Tests
- [ ] End-to-End Tests

## DevOps
- [ ] Docker
- [ ] Docker Compose
- [ ] GitHub Actions
- [ ] CI/CD
- [ ] Environment Variables
- [ ] Health Checks

---

# 52. Documentation Rules Compliance

| # | Rule | Status |
|---|---|---|
| 1–6 | Documentation only; no source edits, implementation files, migrations, installs, or commands | ✅ This file is documentation only (pseudocode/conceptual snippets only) |
| 7 | Do not assume unspecified behavior | ✅ Assumptions are labeled **Assumption** (e.g., delivery modeled as a separate action; one-delivery-per-driver; COD; single restaurant) |
| 8 | Mark recommendations | ✅ Marked with 💡 |
| 9–11 | Practical architecture; no unnecessary microservices/abstractions | ✅ Modular monolith; no generic repository |
| 12 | Explain WHY | ✅ Throughout, esp. §6, §17, §28, §41 |
| 13 | Explain relationships between Clean Architecture, CQRS, MediatR, EF Core, SignalR, Redis, JWT, Docker, CI/CD | ✅ §6, §8, §14, §36, §50 |
| 14–16 | Diagrams, tables, simple-before-technical | ✅ |
| 17 | Request flow frontend → database | ✅ §8.2, §8.4, §37 |
| 18 | Real-time flow backend → customer | ✅ §13, §37, §38 |
| 19 | MediatR + SignalR cooperation | ✅ §8.7, §14 |
| 20 | MVP vs Future separated | ✅ §39 (and 🟢/🔵 markers throughout) |

---

### Open questions for the product owner (to confirm before building)

1. Should customers be able to cancel after `Confirmed`? (This document: no.)
2. Does the driver accept *before* the order is `Ready`, or only after? (This document: assigned when `Ready`, driver accepts, then starts delivery.)
3. Is payment cash-on-delivery for v1? (Assumed yes.)
4. Is there one restaurant only? (Assumed yes.)
5. Should the customer see the driver's location as soon as the driver *accepts*, or only at `OutForDelivery`? (This document: at `OutForDelivery`.)
6. Is stock tracking required? (Assumed no; `IsAvailable` flag only.)

*End of document.*
