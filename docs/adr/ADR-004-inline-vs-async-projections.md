# ADR-004: Inline vs Async Projections

**Status**: Accepted  
**Date**: 2026-02-21

## Context

The system uses event sourcing with Marten. Projections materialize events into read models. With 10,000 concurrent voters, the choice between inline and async projections directly impacts write throughput.

- **Inline projections** block the event append until the projection finishes. They guarantee the read model is updated before the command is considered successful.
- **Async projections** decouple the write path from downstream consumers. The event append is fast; the projection happens later.

## Decision

Use **async projections for everything heavy** (read DB updates, SignalR notifications, cache invalidation) and a **lightweight inline projection only for Redis vote counters**.

### Inline projection scope (strict)
- Redis `HINCRBY` for vote counters only.
- Runs **after** the event-store transaction commits (not inside it).
- O(1), atomic, microsecond-level — does not block throughput.

### Async projection scope
- Marten read database updates.
- SignalR real-time notifications.
- FusionCache backplane sync.
- Cache invalidation broadcasts.

## Consequences

- Write throughput is not bottlenecked by heavy projection work.
- Redis counters reflect votes within ~10–20 ms of event commit.
- Read database updates are eventually consistent (50–200 ms delay acceptable).
- The inline projection is best-effort; if Redis is down, it is skipped without blocking the write path.
