[Home](../../../README.md) / [KPI 1](../README.md) / **Idempotency**

# Idempotency Keys

> **References:**
> - [Idempotency: The Final Shield Against Duplicate Transactions in Distributed Systems (Viblo)](https://viblo.asia/p/idempotency-la-chan-cuoi-cung-ngan-chan-trung-lap-giao-dich-trong-he-thong-phan-tan-1XVOWO8PVMz)
> - [What Is Idempotency? Designing Retry-Safe APIs in Distributed Systems (Viblo)](https://viblo.asia/p/idempotency-la-gi-cach-thiet-ke-api-an-toan-khi-retry-trong-he-thong-phan-tan-lZL9Xqo8JQK)

## 1. Concept & Problem Solved
An operation is **idempotent** if executing it multiple times produces the same result as executing it once. HTTP `GET`, `PUT`, and `DELETE` are naturally idempotent, whereas `POST` (creating an order, holding inventory, charging a card) is not. When a network timeout occurs after the server commits a `POST` request, the client does not know if it succeeded and may retry—causing double charges or duplicate bookings. Idempotency keys eliminate this risk.

## 2. How It Works / Common Approaches

```mermaid
sequenceDiagram
    participant Client
    participant Filter as Idempotency Middleware/Filter
    participant Store as Cache / DB Store
    participant Handler as Endpoint Handler

    Client->>Filter: POST /action (Idempotency-Key: uuid)
    Filter->>Store: Lookup key
    alt Cache Miss (First Attempt)
        Filter->>Handler: Execute business logic
        Handler-->>Filter: 201 Created + JSON body
        Filter->>Store: Save status + body (with TTL)
        Filter-->>Client: 201 Created
    else Cache Hit (Retry)
        Store-->>Filter: Stored status + body
        Filter-->>Client: 201 Created (X-Idempotency-Replay: true)
    end
```

1. The client generates a unique key (usually a UUID v4) per logical user action and sends it in the `Idempotency-Key` header.
2. The server scopes the key (e.g., `idempotency:{path}:{key}`) and checks a fast store such as Redis or a database table.
3. On a hit, the server replays the exact saved status code and response payload without re-executing side effects.

## 3. Pros & Cons

| Pros | Cons |
| --- | --- |
| Makes retries safe for payments and state-changing `POST` endpoints | Adds a cache/database lookup on every protected request |
| Transparent to business logic when implemented as a filter/middleware | Needs careful handling of concurrent in-flight duplicates and TTL sizing |
| Simple client integration (generate one UUID per user action) | Reusing the same key for a different payload can return stale results if unchecked |

## 4. Best Practices & When to Use
- **Use on all non-idempotent mutations:** Especially payments, reservations, order creation, and external webhook processing.
- **Cache only deterministic outcomes:** Typically cache `2xx` responses (not transient `5xx` errors) so clients can still retry after temporary server failures.
- **Set a sensible TTL:** Expire stored keys (e.g., minutes for short checkout flows, 24 hours for payment APIs) to bound storage growth.
- **Signal replays explicitly:** Add a response header such as `X-Idempotency-Replay: true` to aid debugging and observability.
