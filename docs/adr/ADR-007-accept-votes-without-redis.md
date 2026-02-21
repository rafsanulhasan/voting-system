# ADR-007: Accept Votes Even If Redis Is Down

**Status**: Accepted  
**Date**: 2026-02-21

## Context

Redis serves as the live tally buffer and FusionCache backplane. The question is whether voting should pause when Redis is unavailable.

## Decision

The system **must accept votes regardless of Redis availability**. Redis cannot be part of the critical write path.

### Critical path (must succeed)

1. Append event(s) to the Marten event store.
2. Append outbox messages.
3. Commit transaction.
4. Return 202 Accepted.

### Non-critical path (best effort)

- Inline Redis counter update.
- Async projection to read database.
- SignalR notifications.
- Cache invalidation.
- Memory cache updates.
- Backplane sync.

## Rationale

- The event store is the single required dependency.
- Redis is a cache, not a database — it must be optional.
- 10,000 concurrent voters should never be blocked by a cache outage.
- The system has a three-layer resilience model: Redis → RabbitMQ fallback → in-memory cache.

## Consequences

- Voting continues without interruption during Redis outages.
- The global circuit breaker manages mode switching (see ADR-008, ADR-009).
- When Redis is down, in-memory caches on each node serve live tallies.
- When Redis recovers, a rebuild job restores counters from the event store.
