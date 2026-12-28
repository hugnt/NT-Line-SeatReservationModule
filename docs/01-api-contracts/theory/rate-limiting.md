[Home](../../../README.md) / [KPI 1](../README.md) / **Rate Limiting**

# Rate Limiting

> **Reference:** [API Rate Limiting and Common Algorithms (Viblo)](https://viblo.asia/p/api-rate-limiting-la-gi-va-mot-so-thuat-toan-hay-dung-bJzKmPyr59N)

## 1. Concept & Purpose
**Rate Limiting** is a mechanism that controls the number of requests a client (user, IP address, or service) is allowed to send to a server/API within a specific period of time. When the allowed limit is exceeded, the server rejects the request and typically returns an HTTP error status code (`429 Too Many Requests`).

Why it is used:
- Prevent **DDoS** attacks, **brute-force** attacks (password guessing), and **data-crawling bots**.
- Protect system resources (**CPU, RAM**, etc.) from sudden overload.
- Control infrastructure costs and enforce service tiers/plans.

---

## 2. Common Algorithms

### 2.1. Fixed Window (*"History-Checking"* Mindset)
Windows open (reset) at fixed, predetermined points in time (for example, `1:00`, `2:00`, `3:00`). Within an open window, only a fixed configured number of requests is permitted.

![Fixed Window Rate Limiting](../../assets/rate-limit-fixed-window.png)

### 2.2. Sliding Window (*"History-Checking"* Mindset)
- **Sliding Window Log:** The first window opens when the first request arrives. Whenever a new request arrives, the limiter looks back over the configured time span from that exact request timestamp (e.g., the previous 60 seconds) to check whether another request is allowed (the check window depends on the request's arrival time rather than a fixed clock boundary). The next window opens after the current window's duration expires (note: if the request quota in the current window is exhausted while time remains, requests must wait until the next window opens).
  - *Drawback:* Must store exact timestamps of requests to calculate accurate counts, which consumes extra resources and RAM.

![Sliding Window Log Rate Limiting](../../assets/rate-limit-sliding-window-log.png)
- **Sliding Window Counter:** Estimates the number of requests over the lookback window (`-60s`) without storing detailed logs, using only two counters (`prev` and `cur`):
  $$\text{Estimated Total} = \text{cur} + \left(\text{prev} \times \text{\% of overlapping time in the previous window}\right)$$
- **Sliding Window Segment:** Instead of storing just two counters, divides a single window into smaller segments and records how many requests were used in each segment. When a request arrives, it looks back (`-60s`) to determine which segment to start summing from.

### 2.3. Token Bucket (*"Resource Allocation / Flow Throttling"* Mindset)
Suppose you configure: **Bucket capacity = 5 tokens**, **Refill rate = 1 token / second** (the bucket starts full with 5 tokens).

| Time | Event | Remaining Tokens | Result |
| --- | --- | --- | --- |
| **0s** | User opens the homepage and sends 5 requests at once | `5 - 5 = 0` | All 5 allowed (burst permitted) |
| **0.5s** | User sends 1 more request | `0` | Blocked (`429`) because the bucket is empty |
| **1s** | System automatically refills `+1` token | `1` | Bucket has 1 token again |
| **1.2s** | User sends 1 request | `1 - 1 = 0` | Allowed |
| **2s – 10s** | User sends nothing (8 seconds pass) | Max `5` | Refills up to 5 and stops (3 excess tokens overflow/discarded) |

### 2.4. Concurrency Limiting
Suppose a PDF Report Export API takes **5 seconds** to process, configured with **`PermitLimit = 2`** (maximum 2 requests running simultaneously) and **`QueueLimit = 1`** (maximum 1 request waiting in queue).

| Time | Event | Running (Slots) | Queue | Result |
| --- | --- | --- | --- | --- |
| **0s** | Requests A and B arrive | `A, B` (`2/2`) | Empty (`0/1`) | Both A and B allowed |
| **1s** | Request C arrives | `A, B` (`2/2`) | `C` (`1/1`) | Waits in queue |
| **2s** | Request D arrives | `A, B` (`2/2`) | `C` (`1/1` — Full) | Blocked immediately (`429`) |
| **5s** | Request A finishes | `B, C` (`2/2`) | Empty (`0/1`) | A releases its slot → C automatically starts running |
