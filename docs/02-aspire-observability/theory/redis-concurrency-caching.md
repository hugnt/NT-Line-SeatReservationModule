[Home](../../../README.md) / [KPI 2](../README.md) / **Redis Concurrency & Caching**

# Redis Caching & Concurrency Control

## 1. Concept & Problem Solved
High-traffic booking and e-commerce systems face two classic bottlenecks: repeated reads of mostly-static data (overloading the primary database) and concurrent writes targeting the same scarce resource (causing double-booking race conditions). In-memory stores like **Redis** offload hot reads and store short-lived ephemeral state (holds, idempotency keys), while atomic locking mechanisms prevent conflicting writes.

## 2. How It Works / Common Approaches

| Pattern | How It Works | Typical Use Case |
| --- | --- | --- |
| **Cache-Aside (Read-Through)** | Check cache → on miss, load from DB, write to cache with TTL → return | Catalogs, seat maps, reference pricing |
| **Explicit Invalidation** | Delete the cache key immediately after any state mutation | Keeping read views fresh after bookings/cancellations |
| **TTL-Backed Ephemeral State** | Store temporary objects with an automatic expiration time | Checkout holds, OTPs, idempotency response caches |
| **Atomic Locking** | Serialize check-and-update via an atomic gate, DB transaction, or Redis `SET NX PX` / Lua script | Preventing two users from claiming the same item simultaneously |

## 3. Pros & Cons

| Pros | Cons |
| --- | --- |
| Sub-millisecond read latency reduces primary DB load | Stale reads if write paths forget to invalidate cache keys |
| Native TTL automatically cleans up expired holds and keys | Single-node in-process locks (e.g., `SemaphoreSlim`) do not coordinate across multiple API replicas |
| Ideal for ephemeral data that does not belong in permanent tables | Redis memory is finite; unbounded keys without TTL can cause evictions |

## 4. Best Practices & When to Use
- **Always set a TTL:** Every cache entry, hold, and idempotency record should expire automatically as a safety net.
- **Invalidate on every mutation:** Pair short TTLs with explicit cache removal whenever underlying state changes.
- **Keep locks atomic and all-or-nothing:** When reserving multiple items together, validate all of them inside the same atomic boundary so partial locks never leak.
- **Upgrade locking when scaling horizontally:** In-process locks plus DB transactions work well for single-node or relational DB workloads; for multi-instance stateless clusters, use database row locks, optimistic concurrency tokens, or distributed Redis Lua locks.
