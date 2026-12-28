[Home](../../../README.md) / [KPI 1](../README.md) / **Integration Testing**

# Integration Testing

## 1. Concept & Problem Solved
Unit tests verify isolated classes using mocks, but many production bugs happen at the boundaries: HTTP routing, serialization, middleware ordering, rate-limit headers, Redis caching, database transactions, and DI wiring. Integration tests boot the real application with real or containerized dependencies to verify end-to-end behavior.

## 2. How It Works / Common Approaches

| Approach | How It Runs | Best Fit |
| --- | --- | --- |
| **In-Process Test Server** | Hosts the API in memory (`WebApplicationFactory`) with mocked/faked external services | Fast HTTP contract and middleware tests |
| **Containerized Integration Tests** | Uses Testcontainers or Aspire Testing to boot real Redis/DB containers alongside the API | Verifying caching, concurrency, locking, health checks, and real wire protocols |
| **Shared Collection Fixture** | Boots the environment once per test collection and reuses it across test classes | Keeping container startup fast while maintaining isolated test data per test |

## 3. Pros & Cons

| Pros | Cons |
| --- | --- |
| High confidence: tests real HTTP, DI, middleware, and infrastructure | Slower to start than pure unit tests |
| Catches configuration, serialization, and concurrency bugs mocks hide | Requires a container runtime (e.g., Docker) on dev machines and CI |
| Acts as executable documentation of API contracts | Shared state between tests can cause flakiness if test data collides |

## 4. Best Practices & When to Use
- **Isolate data per test:** Use unique IDs (distinct user IDs, idempotency keys, or resource IDs) in every test so tests can run safely against a shared fixture.
- **Test full user journeys:** Exercise realistic flows (create → confirm → read, or concurrent race conditions) rather than only single endpoints.
- **Disable unneeded UI/dashboards in test hosts:** Skip frontend dev servers and observability dashboards during automated test runs to save startup time and memory.
- **Balance the test pyramid:** Use unit tests for pure business rules and integration tests for contracts, persistence, caching, and resilience policies.
