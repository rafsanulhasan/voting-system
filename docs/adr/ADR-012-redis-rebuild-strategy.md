# ADR-012: Redis Rebuild Strategy (Delta Replay with GUIDv7)

**Status**: Accepted  
**Date**: 2026-02-21

## Context

When Redis recovers after downtime, vote counters must be rebuilt. Two approaches:

- **Full replay**: Replay all `VoteCasted` events for the poll. Simple but expensive for polls with many votes.
- **Delta replay**: Replay only events since Redis went down. Faster but requires tracking the "Redis down since" point.

## Decision

Use **delta replay** with **GUIDv7 event IDs** as the tracking mechanism. The rebuild behavior differs based on poll state:

| Poll State | Rebuild Behavior |
|------------|-----------------|
| **Poll finished** | Rebuild **immediately** — no more votes, no race conditions, no throttling needed. |
| **Poll ongoing** | Rebuild via **controlled background job** — incremental delta replay. New inline projections continue writing to Redis during rebuild. |

### Delta tracking with GUIDv7

- When Redis goes down, record the last successfully processed event ID (GUIDv7).
- When Redis recovers, replay events where `EventId > LastRedisGoodEventId`.
- GUIDv7 has a monotonic timestamp prefix — perfect for ordering without a central sequence generator.

## Rationale

- GUIDv7 encodes timestamps in the first 48 bits, providing monotonic ordering and global uniqueness.
- Sequence numbers require a central allocator and can skip, reset, or collide under partition.
- Delta replay scales to millions of votes — minimal load on PostgreSQL.
- Background job ensures no write blocking during ongoing polls.

## Consequences

- Fast rebuild — only events since the outage are replayed.
- Minimal load on PostgreSQL and the leader node.
- No lost votes, no double-counting, no race conditions.
- For ongoing polls, inline projections and the rebuild job can run concurrently using atomic Redis operations and GUIDv7 versioning.
