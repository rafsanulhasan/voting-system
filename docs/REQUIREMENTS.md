# Voting System — Requirements

## 1. Overview

An online voting system where administrators create polls and voters participate in real-time. The system must handle high concurrency (10,000 simultaneous voters), enforce single-vote-per-user constraints, and provide real-time monitoring of results.

---

## 2. Functional Requirements

### 2.1 Poll Management (Admin)

| ID | Requirement |
|----|-------------|
| FR-01 | Admins can create a poll with a question and a set of answer options. |
| FR-02 | Admins specify a **start time** and **duration** for each poll. |
| FR-03 | If the admin enables **auto-start**, the poll starts automatically at the configured time. |
| FR-04 | Poll lifecycle states: `Open` → `RecalculatingResults` → `Completed`. |
| FR-05 | When a poll finishes, the system transitions to `RecalculatingResults`, computes final tallies, persists them, and transitions to `Completed`. |
| FR-06 | After finalization, a SignalR notification is sent to all connected clients announcing final results are ready. |

### 2.2 Voting

| ID | Requirement |
|----|-------------|
| FR-07 | Each voter can vote on a poll **only once**. Duplicate votes are rejected. |
| FR-08 | Voter identity is tracked by **user ID**, **source IP**, or **MAC address**. |
| FR-09 | The system must handle **10,000 concurrent voters** on a single poll. |
| FR-10 | Vote submission returns **HTTP 202 Accepted** immediately; processing is asynchronous. |
| FR-11 | Failed vote processing requests are routed to a **dead letter queue**. |

### 2.3 Real-Time Monitoring

| ID | Requirement |
|----|-------------|
| FR-12 | Active poll vote counts are visible in **real time** via SignalR. |
| FR-13 | Vote count updates in the UI may have a slight delay (50–200 ms) — eventual consistency is acceptable during active voting. |
| FR-14 | When a poll finishes, final results are displayed after finalization completes. |

### 2.4 Read Path

| ID | Requirement |
|----|-------------|
| FR-15 | Poll data is read from **cache first**, then from the **read database** on cache miss. |
| FR-16 | All read repository get methods are cached via the cached repository decorator. Cache is invalidated after any mutation operation. |

---

## 3. Non-Functional Requirements

| ID | Requirement |
|----|-------------|
| NFR-01 | **Concurrency**: Support 10,000 simultaneous voters per poll without degradation. |
| NFR-02 | **Availability**: The system must accept votes even if Redis is completely down. |
| NFR-03 | **Consistency**: Event store is the single source of truth. Read models and caches are eventually consistent. |
| NFR-04 | **Latency**: Vote submission response time must be minimal (immediate 202 return). Redis counter update latency ≤ 10–20 ms after event commit. |
| NFR-05 | **Resilience**: Three-layer cache resilience — Redis → RabbitMQ fallback → in-memory cache. |
| NFR-06 | **Exactly-once finalization**: Final vote tallies are computed exactly once per poll using PostgreSQL advisory locks. |
| NFR-07 | **Scalability**: Multi-node API deployment with coordinated cache invalidation. |

---

## 4. Technology Stack

| Component | Technology |
|-----------|------------|
| Backend API | .NET (ASP.NET Core) |
| Frontend | Blazor |
| Event Store | Marten (PostgreSQL) |
| Read Database | Marten (document store, same PostgreSQL) |
| Messaging | Wolverine + RabbitMQ |
| HTTP Endpoints | Wolverine.HTTP |
| Caching | FusionCache (hybrid: in-memory + Redis) |
| Cache Backplane | Redis pub/sub (via FusionCache) |
| Real-Time | SignalR (via Wolverine transport) |
| Distributed Cache | Redis |
| Relational DB | PostgreSQL |
| Containerization | Docker Compose |
| Validation | FluentValidation (via Wolverine) |
| DI Decoration | Scrutor |

---

## 5. Actors

| Actor | Description |
|-------|-------------|
| **Admin** | Creates and manages polls (questions, answers, schedule, auto-start). |
| **Voter** | Submits a single vote per poll. Views real-time results. |
| **System** | Auto-starts polls, finalizes results, manages circuit breakers, sends notifications. |
