[Home](../../../README.md) / [KPI 3](../README.md) / **DI Lifetimes & Validation**

# DI Lifetimes & Container Validation

## 1. Concept & Problem Solved
In ASP.NET Core, choosing the wrong service lifetime causes subtle, hard-to-reproduce bugs: memory leaks, cross-request data corruption, or `ObjectDisposedException` under load. The most dangerous mistake is a **Captive Dependency**—when a longer-lived service (Singleton) holds a reference to a shorter-lived service (Scoped), accidentally keeping that scoped instance alive forever across concurrent requests.

## 2. How It Works / Common Approaches

| Lifetime | Instance Scope | Safe Dependencies | Typical Examples |
| --- | --- | --- | --- |
| **Singleton** | One instance for the entire app lifetime | Only other Singletons | `IConnectionMultiplexer`, `ActivitySource`, `Meter`, thread-safe caches |
| **Scoped** | One instance per HTTP request / DI scope | Singletons, Scoped, Transient | `DbContext`, repositories, application services, unit-of-work factories |
| **Transient** | New instance every time it is requested | Any (when resolved from a scope) | Lightweight stateless helpers, mappers |

**Container validation flags (`UseDefaultServiceProvider`):**
- **`ValidateScopes = true`:** Throws immediately if a Scoped service is resolved from the root container or injected into a Singleton (catching Captive Dependencies).
- **`ValidateOnBuild = true`:** Walks the entire service graph during `builder.Build()` and fails fast if any dependency is unregistered or misconfigured.

## 3. Pros & Cons

| Pros | Cons |
| --- | --- |
| Catches missing registrations and captive dependencies at startup, not in production | Slight one-time startup overhead while validating the service graph |
| Modular extension methods (`AddCore`, `AddOutboundAdapters`, `AddInboundAdapters`) keep `Program.cs` clean | Open generics or runtime-only keyed lookups still need integration tests |
| Prevents thread-safety bugs from sharing `DbContext` across requests | Requires discipline to avoid resolving scoped services directly from `app.Services` without `CreateScope()` |

## 4. Best Practices & When to Use
- **Enable both `ValidateScopes` and `ValidateOnBuild` in all environments:** By default ASP.NET Core only enables them in `Development`; turning them on unconditionally protects staging and production too.
- **Always create a scope for startup work:** When running database migrations or seeders in `Program.cs`, wrap resolution in `using var scope = app.Services.CreateScope()`.
- **Organize registrations by architectural layer:** Group DI registrations into focused extension methods per boundary (Core, Inbound Adapters, Outbound Adapters).
- **Never inject Scoped services into Singletons:** If a Singleton genuinely needs a Scoped service, inject `IServiceScopeFactory` and create a short-lived scope per operation.
