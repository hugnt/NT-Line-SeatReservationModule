[Home](../../../README.md) / [KPI 2](../README.md) / **OpenTelemetry & Observability**

# OpenTelemetry & Observability

## 1. Concept & Problem Solved
When an API slows down or fails in production, plain console text is rarely enough to trace *which* request failed, *which* downstream call was slow, or *how often* a business error occurs. **Observability** gives teams visibility into internal system behavior using three correlated telemetry signals—**Logs**, **Metrics**, and **Traces**—standardized by **OpenTelemetry (OTel)** and exported via **OTLP**.

## 2. How It Works / Common Approaches

| Signal | What It Answers | .NET Primitive |
| --- | --- | --- |
| **Structured Logs** | *What happened at a specific moment?* | `ILogger<T>` with structured templates & scopes |
| **Distributed Traces** | *Where did time go across services and operations?* | `ActivitySource` / `Activity` (spans with tags & status) |
| **Metrics** | *How many / how fast over time?* | `Meter`, `Counter<T>`, `Histogram<T>` |
| **Health Probes** | *Is the process alive and ready for traffic?* | `/alive` (liveness) and `/health` (readiness) |

- **Automatic Instrumentation:** Captures HTTP requests, outbound `HttpClient` calls, and .NET runtime stats out of the box.
- **Custom Instrumentation:** Domain-level spans and counters track business KPIs (such as conflicts or completed checkouts) alongside infrastructure metrics.

## 3. Pros & Cons

| Pros | Cons |
| --- | --- |
| Vendor-neutral OTLP works with Aspire Dashboard, Jaeger, Prometheus, Datadog, etc. | High-cardinality tags (e.g., unique IDs on metrics) can cause memory blowup |
| Correlates logs, traces, and metrics via shared `TraceId` / `SpanId` | Excessive tracing on noisy endpoints (like `/health`) creates clutter |
| Separates liveness (`/alive`) from dependency readiness (`/health`) | Requires careful naming conventions for custom meters and spans |

## 4. Best Practices & When to Use
- **Filter out noisy routes:** Exclude `/health` and `/alive` from HTTP tracing so dashboards focus on real traffic.
- **Avoid high-cardinality metric labels:** Put unique IDs (like `reservation.id` or `guest_id`) on **trace span tags**, not on metric dimensions.
- **Separate `/alive` and `/health`:** `/alive` should only check that the process is responsive; `/health` should verify critical dependencies like Redis or databases.
- **Register `ActivitySource` and `Meter` as Singletons:** Both are designed to be long-lived and shared safely across threads.
