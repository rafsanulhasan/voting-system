# ADR-003: Event-Driven Architecture — Async Messaging + Event Sourcing (No Event Streaming)

**Status**: Accepted  
**Date**: 2026-02-21

## Context

Event-driven architecture (EDA) encompasses three distinct patterns:

| Pattern | Purpose | Tools |
|---------|---------|-------|
| **Asynchronous Messaging** | Decouple producers from consumers via a message broker. Commands and integration events are published to queues/exchanges and processed by subscribers. | Wolverine + RabbitMQ |
| **Event Sourcing** | Persist domain state as an append-only sequence of events instead of mutable rows. The event log is the source of truth; current state is rebuilt by replaying events. | Marten (PostgreSQL) |
| **Event Streaming** | Continuously produce and consume ordered, partitioned event streams for real-time analytics, complex event processing, or cross-system replication. | Kafka, Pulsar, EventStoreDB (not used) |

The system needs the first two but **not** event streaming.

## Decision

Adopt **Asynchronous Messaging** and **Event Sourcing** as the two pillars of the event-driven architecture. **Omit event streaming**.

### Asynchronous Messaging

- All write commands arrive via Wolverine.HTTP endpoints and are published as messages to **RabbitMQ**.
- The API returns **202 Accepted** immediately — processing is fully asynchronous.
- Wolverine message subscribers pick up messages, apply business logic, and append events.
- The **outbox pattern** (same-transaction writes) guarantees at-least-once delivery.
- The **inbox pattern** (Wolverine durable inbox) guarantees exactly-once processing.
- Failed messages are routed to a **dead letter queue**.
- SignalR notifications are published via Wolverine's SignalR transport.
- Circuit breaker coordination messages (`RedisCircuitBreakerOpened/Closed`) also flow through RabbitMQ.

### Event Sourcing

- Domain aggregates (e.g., `Poll`) are persisted as ordered event streams in the **Marten event store** (PostgreSQL).
- Events: `PollCreated`, `PollStarted`, `PollEnded`, `PollAnswersAdded`, `UserVoted`.
- Current aggregate state is rebuilt by replaying events via `Apply()` methods on the aggregate.
- **GUIDv7** is used as event/stream IDs for monotonic ordering and delta replay.
- **Inline projections** update Redis vote counters (O(1), after commit).
- **Async projections** update the Marten read database, send notifications, and sync caches.
- The event store + outbox share a single PostgreSQL transaction — no distributed transactions.

### Why Not Event Streaming

| Concern | Why streaming is unnecessary |
|---------|------------------------------|
| Scale | 10,000 concurrent voters is well within RabbitMQ's throughput; Kafka-level partitioning is overkill. |
| Ordering | Marten event streams already provide per-aggregate ordering. Global ordering across aggregates is not required. |
| Analytics | Real-time vote counts are served by Redis counters and SignalR, not a streaming pipeline. |
| Replication | No cross-system replication or CDC (change data capture) requirements. |
| Complexity | Kafka/Pulsar would add significant operational overhead (brokers, ZooKeeper/Raft, partitions, consumer groups) for zero benefit. |
| Rebuild | Read models are rebuilt from the Marten event store, not from a streaming log. |

## Consequences

- Simple, well-understood messaging infrastructure (RabbitMQ + Wolverine).
- Event store provides a complete, auditable history of all state changes.
- No operational burden of a streaming platform.
- If event streaming is ever needed (e.g., cross-system analytics), Kafka can be added later as a consumer of outbox events without changing the core architecture.
