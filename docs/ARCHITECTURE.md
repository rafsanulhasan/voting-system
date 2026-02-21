# Voting System — Architecture

## 1. High-Level Overview

The system follows an **event-sourced, CQRS** architecture with **asynchronous messaging**. The write path is optimized for throughput (10k concurrent votes), while the read path is optimized with a multi-layer caching strategy.

```
┌─────────────┐       ┌──────────────────┐       ┌─────────────┐
│   Blazor    │◄─────►│  Wolverine.HTTP   │◄─────►│  SignalR     │
│  Frontend   │       │   Endpoints       │       │  (Real-time) │
└─────────────┘       └────────┬─────────┘       └──────▲──────┘
                               │                         │
                    ┌──────────▼──────────┐              │
                    │     RabbitMQ        │              │
                    │  (Message Broker)   │              │
                    └──────────┬──────────┘              │
                               │                         │
                    ┌──────────▼──────────┐              │
                    │  Wolverine Message  │──────────────┘
                    │    Subscribers      │
                    └──────────┬──────────┘
                               │
              ┌────────────────┼────────────────┐
              │                │                │
   ┌──────────▼──────┐  ┌─────▼──────┐  ┌──────▼──────┐
   │  Marten Event   │  │   Redis    │  │  Marten     │
   │  Store + Outbox │  │  (Counters)│  │  Read DB    │
   │  (PostgreSQL)   │  │  FusionCache│  │ (Projections)│
   └─────────────────┘  └────────────┘  └─────────────┘
```

---

## 2. Write Path

### 2.1 Poll Creation

```
Client ──► Wolverine.HTTP ──► Publish CreatePollMessage to RabbitMQ ──► Return 202 Accepted
                                         │
                        RabbitMQ Subscriber picks up message
                                         │
                        ┌────────────────▼────────────────┐
                        │  Single Transaction (Marten):    │
                        │  1. Append PollCreated event     │
                        │  2. Write outbox messages        │
                        │  3. Commit                       │
                        └────────────────┬────────────────┘
                                         │
                        ┌────────────────▼────────────────┐
                        │  Outbox subscribers:             │
                        │  • Store in Redis cache          │
                        │  • Send SignalR notification     │
                        └────────────────┬────────────────┘
                                         │
                        ┌────────────────▼────────────────┐
                        │  Async Projection:               │
                        │  • Update Marten read database   │
                        └─────────────────────────────────┘
```

### 2.2 Voting (10k Concurrent Users)

```
Client ──► Wolverine.HTTP ──► Publish VoteMessage to RabbitMQ ──► Return 202 Immediately
                                         │
                        RabbitMQ Subscriber picks up message
                                         │
                        ┌────────────────▼────────────────┐
                        │  CRITICAL PATH (must succeed):   │
                        │  Single Transaction (Marten):    │
                        │  1. Append VoteCasted event      │
                        │  2. Write outbox messages         │
                        │  3. Commit                       │
                        └────────────────┬────────────────┘
                                         │
                        ┌────────────────▼────────────────┐
                        │  BEST-EFFORT (after commit):     │
                        │  Inline Projection:              │
                        │  • Redis HINCRBY vote counter    │
                        │    (O(1), atomic, microseconds)  │
                        └────────────────┬────────────────┘
                                         │
                        ┌────────────────▼────────────────┐
                        │  ASYNC (non-blocking):           │
                        │  • Update Marten read database   │
                        │  • Send SignalR notification     │
                        │  • FusionCache sync via backplane│
                        └─────────────────────────────────┘
```

**Key principle**: The event store is the **only synchronous dependency**. Redis, read DB, SignalR, and cache updates are all non-critical-path.

---

## 3. Read Path

```
Client Request
     │
     ▼
CachedRepository Decorator (Scrutor)
     │
     ├── Cache HIT ──► Return cached value
     │
     └── Cache MISS
              │
              ▼
         Marten Read Database
              │
              ▼
         Cache result ──► Return value
```

Reads flow through a layered caching architecture:

1. **FusionCache memory layer** (per-node, fastest)
2. **FusionCache Redis layer** (shared across nodes)
3. **Marten read database** (PostgreSQL document store)

All get methods on read repositories are cached via the cached repository decorator. The decorator also invalidates the relevant cache entries after any mutation (insert/update/delete).

---

## 4. Caching Architecture

### 4.1 Layered Design

```
Application Layer
       │
IDataRepository<T>
       │ (decorated by Scrutor)
ICachedDataRepository<T>
       │
IPollCacheService / IVoteCacheService   (domain-specific)
       │
ICacheService                           (generic: Get, Set, Remove)
       │ (decorated with Redis/Memory circuit-breaker switch)
FusionCache
       │
Redis / Memory
```

Separately:
```
IBackplaneService
    ├── Redis pub/sub  (when Redis is healthy)
    └── RabbitMQ       (fallback when Redis is down)
```

### 4.2 Component Responsibilities

| Component | Responsibility |
|-----------|---------------|
| `ICacheService` | Low-level generic cache abstraction: `GetAsync<T>`, `SetAsync<T>`, `RemoveAsync`. No domain logic. Wrapped with circuit-breaker decorator for Redis/memory switching. |
| `IPollCacheService` | Domain-specific poll caching. Knows cache keys (`poll:{id}`), TTL rules, invalidation rules. Injects `ICacheService`. |
| `IVoteCacheService` | Domain-specific vote count caching. Knows cache keys (`vote-counts:{pollId}`), TTL rules, Redis HINCRBY for live counters. Injects `ICacheService`. |
| `ICachedDataRepository<T>` | Decorator over `IDataRepository<T>`. Intercepts **all get methods** — returns cached data if available, falls back to repository, caches result. **Also invalidates** the relevant cache entries after any mutation operation. |
| `IBackplaneService` | Cache synchronization across nodes. Uses Redis pub/sub when healthy, RabbitMQ when Redis is down. Publishes invalidation and vote update messages. |

### 4.3 Cache Key Conventions

| Key Pattern | Data | TTL |
|-------------|------|-----|
| `poll:{pollId}` | Poll metadata (question, options, schedule) | No TTL (rarely changes) |
| `vote-counts:{pollId}` | Live vote tallies during active poll | Short TTL (1–5 seconds) |
| `vote-counts:{pollId}` | Final vote tallies after poll ends | No TTL (immutable, cached forever) |
| `poll-state:{pollId}` | Poll lifecycle state | No TTL |

### 4.4 Cache Invalidation

- **Key-only invalidation** (no cascading / dependency graphs).
- **Domain repositories** trigger invalidation on mutations (insert/update).
- **Event projections** also trigger invalidation when events are applied.
- **Cached repository decorators** cache all reads **and** invalidate the relevant cache entries after mutations.

```
Mutation path:
  PollRepository.Update(poll)
      → PollCacheService.RemovePollAsync(poll.Id)
      → BackplaneService.PublishInvalidation("poll:{pollId}")

Event projection path:
  PollUpdated event
      → PollCacheService.RemovePollAsync(poll.Id)
      → BackplaneService.PublishInvalidation("poll:{pollId}")
```

---

## 5. Redis Resilience — Global Circuit Breaker

The system must accept votes even if Redis is completely unavailable. A global circuit breaker coordinates all API nodes.

### 5.1 Circuit Breaker Design

| Aspect | Design Choice |
|--------|--------------|
| Detection | **Active** — health checks + circuit breaker (not passive) |
| Scope | **Global** — all nodes switch modes together instantly |
| Coordination | **RabbitMQ** messages (`RedisCircuitBreakerOpened` / `RedisCircuitBreakerClosed`) |
| Leader election | **PostgreSQL advisory locks** (no extra infrastructure) |
| Probing strategy | **Exponential backoff with adaptive probing** |
| Failure threshold | **3 consecutive failures** before opening the circuit |
| Backoff schedule | 1s → 2s → 4s → 8s → 16s → 30s (cap) |

### 5.2 Three-Layer Resilience Model

```
Layer 1: Redis            ← Primary shared live tally buffer + FusionCache backplane
Layer 2: RabbitMQ          ← Fallback synchronization when Redis is down
Layer 3: Memory Cache      ← Emergency local fallback per-node
```

### 5.3 Circuit Breaker Flow

```
Leader node probes Redis (exponential backoff)
     │
     ├── Redis healthy ──► Normal mode (Redis + FusionCache backplane active)
     │
     └── 3 consecutive failures
              │
              ▼
         Publish: RedisCircuitBreakerOpened (via RabbitMQ)
              │
              ▼
         All nodes:
           • FusionCache.DisableDistributedCache()
           • FusionCache.DisableBackplane()
           • Switch to memory-only mode
           • Inline projections publish VoteCountUpdated events instead
           • UI stays real-time via SignalR
              │
         Leader continues probing (exponential backoff, max 30s)
              │
              ├── Redis recovers
              │         │
              │         ▼
              │    Publish: RedisCircuitBreakerClosed (via RabbitMQ)
              │         │
              │         ▼
              │    All nodes:
              │      • FusionCache.EnableDistributedCache()
              │      • FusionCache.EnableBackplane()
              │      • Switch back to Redis-first mode
              │      • Trigger rebuild job
              │
              └── Redis rebuild strategy:
                    • Poll finished → rebuild immediately (full replay)
                    • Poll ongoing  → background job (delta replay using GUIDv7)
```

### 5.4 FusionCache Runtime Mode Switching

FusionCache supports enabling/disabling the distributed cache and backplane at runtime. The mode switch is implemented inside `ICacheService` using the **decorator pattern** (registered via Scrutor). The decorator reads the global circuit breaker state and toggles FusionCache layers transparently.

---

## 6. Redis Rebuild Strategy

When Redis recovers after downtime, counters must be rebuilt.

| Poll State | Rebuild Strategy |
|------------|-----------------|
| **Poll finished** | Rebuild **immediately** — no more votes, no concurrency risk. Full replay from event store. |
| **Poll ongoing** | Rebuild via **controlled background job** — delta replay only. Replays events where `EventId > LastRedisGoodEventId` (using GUIDv7 timestamps). Inline projections continue writing new votes to Redis during rebuild. |

**GUIDv7** is used as event/stream IDs, providing monotonic timestamps for efficient delta queries without a central sequence generator.

---

## 7. Poll Finalization Pipeline

When a poll ends, the system finalizes results in an atomic, exactly-once operation.

```
1. Poll duration expires
        │
        ▼
2. Emit PollFinished event
   Inline projection sets state → "RecalculatingResults"
        │
        ▼
3. Schedule FinalizePollResults(pollId) message → RabbitMQ
        │
        ▼
4. Subscriber acquires poll-specific advisory lock:
   SELECT pg_try_advisory_xact_lock(hash(pollId))
        │
        ├── Lock NOT acquired → exit (another node is finalizing)
        │
        └── Lock acquired
                │
                ▼
5. Atomic finalization (single PostgreSQL transaction):
   a. Load all VoteCasted events (GUIDv7 ordered)
   b. Compute final vote counts (in-memory aggregation)
   c. Write final results to Marten read database
   d. Write final results to cache (no TTL — forever)
   e. Update poll state → "Completed"
   f. Commit transaction
        │
        ▼
6. Publish PollResultsFinalized(pollId)
        │
        ▼
7. Wolverine handler sends SignalR notification
   → All clients receive "FinalResultsReady"
```

**Key guarantees**:
- **Exactly-once** finalization per poll (via `pg_try_advisory_xact_lock`)
- **Poll-specific** locks allow multiple polls to finalize concurrently
- **Transaction-scoped** lock auto-releases on commit/rollback
- **Atomic** read DB + cache update in a single transaction

---

## 8. Projection Strategy

| Projection Type | Where Used | Rationale |
|-----------------|-----------|-----------|
| **Inline** | Redis vote counters (`HINCRBY`) | O(1), atomic, microseconds. Best-effort, runs after event-store transaction commits. Does not block the critical write path. |
| **Async** | Marten read database updates, SignalR notifications, cache invalidation | Decoupled from write path. Scales horizontally. Handles expensive/fan-out work. |

---

## 9. Messaging Patterns

### 9.1 Outbox Pattern
All outbox messages are written in the **same transaction** as the event append. This guarantees at-least-once delivery without distributed transactions.

### 9.2 Inbox Pattern
Wolverine's durable inbox on the RabbitMQ listener ensures **exactly-once processing** of incoming messages (idempotent message handling with deduplication).

### 9.3 Dead Letter Queue
Failed message processing is routed to a dead letter queue for later inspection and retry.

---

## 10. Duplicate Vote Prevention

Duplicate votes are prevented at the **aggregate level** within the event store. The `Poll` aggregate maintains a `ConcurrentDictionary<string, PollAnswer>` of user answers. When a `UserVoted` event is applied, the aggregate checks for an existing entry by `UserId` and rejects duplicates.

---

## 11. Architectural Style

The system combines three complementary architectural patterns (see ADR-001, ADR-002, ADR-003):

### 11.1 Event-Driven Architecture (EDA)

Two pillars — **Asynchronous Messaging** and **Event Sourcing** — with no event streaming:

| Pillar | Implementation | Purpose |
|--------|---------------|--------|
| Async Messaging | Wolverine + RabbitMQ | Decouple write commands from processing. Outbox/inbox patterns for reliability. |
| Event Sourcing | Marten (PostgreSQL) | Persist domain state as append-only events. Rebuild state by replaying. |
| ~~Event Streaming~~ | ~~Kafka / Pulsar~~ | Not needed — 10k voters is within RabbitMQ throughput; no cross-system replication. |

### 11.2 Vertical Slice Architecture (VSA)

Each module (bounded context) is a **separate project**. Slice boundaries are enforced at compile time.

### 11.3 Clean Architecture Within Each Slice

Each module project follows the dependency rule internally:

```
Presentation → Application → Domain
                    ↑
             Infrastructure
```

Domain has zero framework dependencies. Infrastructure implements domain interfaces.

---

## 12. Project Structure

```
VotingSystem.sln
├── VotingSystem.Polls/               # Polls module (vertical slice — own project)
│   ├── Domain/                       # Aggregates, events, commands, queries, messages
│   ├── Application/                  # Command/query handlers
│   ├── Infrastructure/               # Message handlers, event handlers, projections
│   └── Presentation/                 # Wolverine.HTTP endpoints
│
├── VotingSystem.ApiService/          # Composition root — wires all modules
│   └── Infrastructure/
│       ├── Database/                 # Marten + DbContext configuration
│       └── Settings/                 # AppSettings
│
├── VotingSystem.Shared/              # Shared kernel — cross-cutting abstractions
│   └── Domain/
│       ├── Abstractions/             # IEvent, IDomainEvent, IMessage interfaces
│       ├── Entities/                 # Shared base entities
│       └── ValueObjects/             # PollId, AnswerId, VoteId
│
├── VotingSystem.Web/                 # Blazor frontend
├── VotingSystem.Tests/               # Tests
├── docker-compose.yml                # PostgreSQL, Redis, RabbitMQ
└── docs/                             # Architecture documentation
```

### Project dependency graph

```
VotingSystem.ApiService (composition root)
    ├── VotingSystem.Polls
    │       └── VotingSystem.Shared
    ├── VotingSystem.Shared
    └── (future modules)
```

---

## 13. Infrastructure (Docker Compose)

| Service | Image | Exposed Port |
|---------|-------|-------------|
| PostgreSQL | `postgres:17` | 7432 → 5432 |
| Redis | `redis:7.2.0-alpine` | 7379 → 6379 |
| RabbitMQ | `rabbitmq:4.2.4-management` | 15672 (mgmt), 5672 (AMQP) |
| API | Custom Dockerfile | — |
| Web App | Custom Dockerfile | — |
