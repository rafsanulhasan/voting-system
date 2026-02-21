# ADR-005: Redis Update After Event-Store Transaction Commit

**Status**: Accepted  
**Date**: 2026-02-21

## Context

Two options for when to update Redis vote counters:

- **Option A — Inline (inside the transaction)**: Append event → write outbox → update Redis → commit → return 202. If Redis is slow or unavailable, the entire write pipeline stalls.
- **Option B — After commit**: Append event → write outbox → commit → update Redis → return 202. Redis failures do not block event persistence.

## Decision

Use **Option B — Redis update after the event-store transaction commits**.

## Rationale

- The event store is the **single source of truth**, not Redis.
- Redis is a live tally cache — a best-effort optimization.
- With 10,000 concurrent voters, blocking on Redis inside the transaction would make Redis latency the bottleneck.
- Redis failures should not affect event persistence.
- A tiny window of a few milliseconds where Redis may not reflect the latest vote is acceptable for a real-time UI.

## Consequences

- Event store transactions are fast and isolated.
- Redis failures do not block event persistence or API responses.
- Much better throughput under 10k concurrent writes.
- Redis updates can be retried independently.
- If the inline Redis update fails, the system falls back to async projection.
