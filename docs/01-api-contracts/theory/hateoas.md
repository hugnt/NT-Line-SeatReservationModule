[Home](../../../README.md) / [KPI 1](../README.md) / **HATEOAS**

# HATEOAS (Hypermedia as the Engine of Application State)

> **References:**
> - [Supercharge Your REST APIs with HATEOAS (DEV.to)](https://dev.to/wallacefreitas/supercharge-your-rest-apis-with-hateoas-the-key-to-smarter-self-discoverable-endpoints-5dg3)
> - [Additional Reference Notes](https://share.gemini.google/hU6RkKcemokB)

## 1. Concept & Problem Solved

**HATEOAS** (*Hypermedia as the Engine of Application State*) is a core constraint of REST architecture where the server does not just return raw data—it also attaches **links** and **valid next actions** that the client can perform based on the resource's current state. Simply put, HATEOAS makes an API work like a web page.

### The 4 Levels of API Maturity (`Level 0 → 1 → 2 → 3`)

| Level | Description | Example / Characteristic |
| --- | --- | --- |
| **Level 0** | Uses a single URI (only `POST`) with different request bodies for every operation | XML / SOAP RPC style |
| **Level 1** | Splits into multiple resource URIs, but still only uses `POST` and does not use proper HTTP status codes | Multiple endpoints, single verb |
| **Level 2** | Uses resource URIs with proper HTTP methods (`GET`, `POST`, `PUT`, `DELETE`) and meaningful HTTP status codes | Standard REST API |
| **Level 3** | **HATEOAS** — Level 2 plus dynamic `_links` in the response so the server guides the client through the next available steps | Self-discoverable hypermedia REST |

### What Problems Does It Solve?
- **Decouples Client and Server:** Clients no longer need to hard-code URL lists or duplicate business-state checks (e.g., *"only show the Cancel button if `status == 'PENDING'` and `payment == 'UNPAID'`"*). The server acts as the **Single Source of Truth** that decides which actions are currently valid.
- **Easier API Evolution:** The server can change URL structures or adjust business workflows without breaking older clients, as long as clients follow the relation names (`rel`) returned by the server.
- **Self-Discoverability:** Developers and clients can see how to interact next just by reading the response, reducing reliance on external documentation.

---

## 2. How It Is Used in Real Projects

In practice, HATEOAS is commonly implemented using standard formats such as **HAL (Hypertext Application Language)** or **JSON:API** (especially popular with libraries like Spring HATEOAS in the Java ecosystem).

### Example: State-Driven Order Responses

When a client calls `GET /api/orders/101` while the order is awaiting payment (`PENDING`), the server returns:

```json
{
  "orderId": 101,
  "status": "PENDING",
  "total": 170000,
  "_links": {
    "self":   { "href": "/api/orders/101", "method": "GET" },
    "pay":    { "href": "/api/orders/101/payment", "method": "POST" },
    "cancel": { "href": "/api/orders/101/cancel", "method": "DELETE" }
  }
}
```

Once the order is delivered (`SHIPPED`), the exact same endpoint automatically hides the `pay` and `cancel` links and replaces them with a shipment tracking link:

```json
{
  "orderId": 101,
  "status": "SHIPPED",
  "total": 170000,
  "_links": {
    "self":  { "href": "/api/orders/101", "method": "GET" },
    "track": { "href": "/api/shipments/998", "method": "GET" }
  }
}
```

---

## 3. Pros & Cons

| Pros | Cons |
| --- | --- |
| **Centralizes business logic on the backend:** Prevents permission and state-check logic from being duplicated across Web, iOS, and Android clients and drifting out of sync | **Higher implementation complexity:** The backend must write conditional code to generate links; traditional frontends often struggle to take full advantage of them |
| **Flexible scaling and evolution:** Makes it easier to modify workflows or split backend microservices without forcing users to update their apps immediately | **Increased bandwidth overhead:** Responses grow larger with extra `_links` fields, which can be wasteful for mobile apps |
| **Self-discoverable contracts:** Responses explicitly advertise valid state transitions | **No single universal standard:** Competing formats (HAL, JSON:API, Siren, Collection+JSON) mean tooling is not as unified or widespread as the OpenAPI/Swagger ecosystem of REST Level 2 |

---

## 4. Real-World Adoption & Best Practices

- **Widely used in Public APIs & Enterprise systems:** Large platforms such as the **PayPal API** (multi-step payment workflows), **GitHub API** (pagination via `Link: next, prev` headers), and banking/financial systems with complex state flows rely heavily on hypermedia links.
- **Rarely used "100% purely" in internal web/mobile apps:** For internal React, Vue, or mobile teams, forcing the frontend to parse every `_links` object can feel redundant. Many teams adopt a **pragmatic variation**: using HATEOAS only for pagination, or returning a lightweight array of allowed actions such as `"allowedActions": ["PAY", "CANCEL"]` so the frontend can easily show or hide buttons.
