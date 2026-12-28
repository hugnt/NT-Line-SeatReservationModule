[Home](../../../README.md) / [KPI 2](../README.md) / **.NET Aspire**

# .NET Aspire

## 1. Concept & Problem Solved
Modern distributed applications combine multiple projects (APIs, workers, JavaScript frontends) and backing infrastructure (Redis, databases, message brokers). Managing connection strings, ports, startup order, Docker Compose files, and local telemetry manually slows down onboarding and causes "works on my machine" drift. Developers also end up juggling **multiple separate terminal windows** (one for Docker/Redis, one for each backend API, one for `npm run dev`, etc.) just to boot the system and read logs. **.NET Aspire** solves this with a code-first orchestrator (`AppHost`), standardized service defaults (`ServiceDefaults`), and a built-in local observability dashboard.

## 2. How It Works / Common Approaches

```mermaid
flowchart TB
    AppHost["AppHost (C# Orchestrator)"]
    AppHost -->|Starts & wires| Infra["Containers (Redis, DB, etc.)"]
    AppHost -->|Injects connection strings & env vars| API["Backend Services (ServiceDefaults)"]
    AppHost -->|Proxies / injects service URLs| FE["Frontend Apps (Vite / Node)"]
    API -.->|OTLP Logs, Metrics, Traces| Dash["Aspire Dashboard"]
```

- **AppHost:** A C# project that declares resources (`AddRedis`, `AddProject`, `AddViteApp`), dependencies (`WithReference`), and startup order (`WaitFor`).
- **Automatic Port Allocation & Service Wiring:** Aspire automatically assigns and exposes ports for every resource (Frontend, Backend, Redis, RedisInsight) and injects the resolved endpoints/connection strings as environment variables—eliminating hardcoded ports and `.env` drift:
  - **Backend → Redis:** Calling `.WithReference(cache, connectionName: "cache")` injects `ConnectionStrings__cache` (with the live Redis container's host, port, and password) directly into the API process, so `builder.AddRedisClient("cache")` connects automatically.
  - **Frontend → Backend:** Calling `.WithReference(api)` injects the API's active HTTP/HTTPS endpoints (e.g., `services__<name>__http__0`, `https__0`) and `PORT` into the Vite dev server, allowing the frontend `/api` proxy to route requests to the exact backend port automatically.
- **No Terminal Sprawl (Single Entry Point):** Instead of opening and babysitting 3–4+ separate terminal windows (`docker run`, `dotnet run`, `npm run dev`, etc.), a single `dotnet run` on `AppHost` starts, monitors, and cleanly stops all services together, aggregating every process's `stdout`/`stderr` in the **Console logs** tab of the Aspire Dashboard.
- **ServiceDefaults:** A shared library referenced by backend services to register OpenTelemetry, default health checks (`/health`, `/alive`), HTTP resilience handlers, and service discovery in one call.
- **Aspire Dashboard:** Automatically launches during local development to show resource health, console logs, structured logs, distributed traces, and live metrics.

## 3. Pros & Cons

| Pros | Cons |
| --- | --- |
| Single `dotnet run` boots the entire polyglot stack + containers without opening multiple terminals | Requires a container runtime (Docker/Podman) for infrastructure resources |
| Automatic port allocation & wiring (`FE ↔ BE ↔ Redis`) replaces brittle `.env` and Compose files | Primarily tailored to local development and Aspire-aware deployment targets |
| Built-in OpenTelemetry dashboard with zero extra setup | Adds extra project structure (`AppHost`, `ServiceDefaults`) to small apps |

## 4. Best Practices & When to Use
- **Use `WaitFor` for hard dependencies:** Prevent APIs from crashing on startup by waiting for databases or caches to become healthy.
- **Keep `ServiceDefaults` consistent:** Put cross-cutting telemetry, resilience, and health checks in `ServiceDefaults` so every service behaves identically.
- **Leverage `Aspire.Hosting.Testing`:** Reuse the same `AppHost` definition in integration tests (with optional flags to disable UI/dashboard).
- **Use persistent container lifetimes selectively:** Enable persistent lifetimes for local dev caches/databases when you want faster restarts across runs.
