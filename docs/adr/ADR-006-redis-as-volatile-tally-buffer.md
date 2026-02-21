# ADR-006: Redis as Volatile Live Tally Buffer

**Status**: Accepted  
**Date**: 2026-02-21

## Context

Redis could store full poll state (question, options, metadata, vote counts) or only transient live data.

## Decision

Redis stores **only live vote counts** during active polling. It is treated as a **volatile, high-speed live tally buffer**, not a source of truth.

### Lifecycle

1. **Poll running** → Redis holds live vote counters.
2. **Poll ends** → Redis counts are flushed to the Marten read database.
3. **After finalization** → Redis keys expire or are deleted.
4. **Always** → The Marten event store remains the authoritative history.

## Rationale

- Minimizes Redis memory usage.
- Eliminates risk of Redis becoming a permanent state store.
- Simplifies Redis failure recovery (only counters need rebuilding).
- Final results are persisted in the read database, not dependent on Redis availability.

## Consequences

- Ultra-fast real-time vote count updates during active polls.
- No heavy inline projections needed.
- Redis rebuild after downtime only needs to restore counters, not full state.
- Poll metadata is served from FusionCache memory layer or Marten read database, not Redis.
