[Home](../../../README.md) / [KPI 1](../README.md) / **Validation & OpenAPI**

# Schema Validation & OpenAPI Documentation

## 1. Concept & Problem Solved
APIs must reject malformed or invalid input before it corrupts domain state, and they must return consistent, machine-readable errors so clients know how to react. At the same time, teams need an accurate, up-to-date contract describing every route, header, schema, and status code. Combining structured validation, RFC 7807 `ProblemDetails`, and OpenAPI solves both problems.

## 2. How It Works / Common Approaches

| Layer | Purpose | Common Tools |
| --- | --- | --- |
| **Contract / DTO Validation** | Basic shape checks (required fields, regex, length) at the HTTP boundary | DataAnnotations, JSON Schema |
| **Domain / Rule Validation** | Cross-field, collection, and business-rule checks inside the application core | FluentValidation, Guard clauses |
| **Error Formatting** | Consistent JSON error envelope (`type`, `title`, `status`, `detail`, `instance`) | RFC 7807 / RFC 9457 `ProblemDetails` |
| **API Specification** | Auto-generated OpenAPI JSON + interactive browser explorer | `Microsoft.AspNetCore.OpenApi`, Swagger UI, Scalar |

## 3. Pros & Cons

| Pros | Cons |
| --- | --- |
| Fails fast with clear `400 Bad Request` feedback | Splitting rules across DTOs and domain validators requires clear conventions |
| `ProblemDetails` standardizes error parsing across all frontend/mobile clients | OpenAPI specs can drift if endpoints omit typed response metadata |
| Interactive docs speed up manual testing and onboarding | Exposing Swagger/OpenAPI publicly in production can leak internal API surfaces |

## 4. Best Practices & When to Use
- **Keep business rules in dedicated validators:** Use DTO attributes for basic syntax and FluentValidation for complex rules (e.g., cross-field constraints or pairing rules).
- **Standardize all error responses:** Map both validation errors and domain failures (not found, conflict, forbidden) to `ProblemDetails` with accurate HTTP status codes (`400`, `403`, `404`, `409`).
- **Generate one OpenAPI document per API version:** Keeping `/openapi/v1.json` and `/openapi/v2.json` separate prevents version confusion.
- **Gate interactive UI by environment:** Enable Swagger UI / Scalar in `Development` (or behind authentication in staging) rather than public production.
