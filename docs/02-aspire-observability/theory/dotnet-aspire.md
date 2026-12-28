[Home](../../../README.md) / [KPI 2](../README.md) / **.NET Aspire**

# .NET Aspire

## 1. Concept & Problem Solved
Modern distributed applications combine multiple projects (APIs, workers, JavaScript frontends) and backing infrastructure (Redis, databases, message brokers). Managing connection strings, ports, startup order, Docker Compose files, and local telemetry manually slows down onboarding and causes "works on my machine" drift. **.NET Aspire** solves this with a code-first orchestrator (`AppHost`), standardized service defaults (`ServiceDefaults`), and a built-in local observability dashboard.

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
- **ServiceDefaults:** A shared library referenced by backend services to register OpenTelemetry, default health checks (`/health`, `/alive`), HTTP resilience handlers, and service discovery in one call.
- **Aspire Dashboard:** Automatically launches during local development to show resource health, console logs, structured logs, distributed traces, and live metrics.

## 3. Pros & Cons

| Pros | Cons |
| --- | --- |
| Single `dotnet run` boots the entire polyglot stack + containers | Requires a container runtime (Docker/Podman) for infrastructure resources |
| Strongly typed C# configuration replaces brittle `.env` and Compose files | Primarily tailored to local development and Aspire-aware deployment targets |
| Built-in OpenTelemetry dashboard with zero extra setup | Adds extra project structure (`AppHost`, `ServiceDefaults`) to small apps |

## 4. Best Practices & When to Use
- **Use `WaitFor` for hard dependencies:** Prevent APIs from crashing on startup by waiting for databases or caches to become healthy.
- **Keep `ServiceDefaults` consistent:** Put cross-cutting telemetry, resilience, and health checks in `ServiceDefaults` so every service behaves identically.
- **Leverage `Aspire.Hosting.Testing`:** Reuse the same `AppHost` definition in integration tests (with optional flags to disable UI/dashboard).
- **Use persistent container lifetimes selectively:** Enable persistent lifetimes for local dev caches/databases when you want faster restarts across runs.
