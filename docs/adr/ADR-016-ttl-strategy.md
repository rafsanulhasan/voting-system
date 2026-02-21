# ADR-016: TTL Strategy for Polls and Vote Counts

**Status**: Accepted  
**Date**: 2026-02-21

## Context

Different data types have fundamentally different lifecycles and should have different TTL strategies.

## Decision

| Data | During Active Voting | After Voting Ends |
|------|---------------------|-------------------|
| **Poll metadata** | No TTL | No TTL |
| **Vote counts** | Short TTL (1–5 seconds) | No TTL (cached forever) |

### Poll metadata — No TTL

- Rarely changes.
- Needed for the entire lifetime of the poll (and beyond).
- Safe to cache indefinitely.
- Invalidated only on `PollUpdated` events or explicit repository mutations.

### Vote counts during voting — Short TTL (1–5 seconds)

- Change constantly under high concurrency.
- Short TTL ensures fresh data while avoiding cache stampede and excessive Redis writes.
- Inline projection (`HINCRBY`) keeps Redis counters near-real-time.

### Vote counts after voting — No TTL (immutable)

- Final results never change once computed.
- No invalidation needed.
- No TTL churn.
- Safe to cache forever in both Redis and memory.

### TTL transition trigger

When the poll finishes, the system:

1. Emits `PollFinished` event.
2. Schedules `FinalizePollResults` message to RabbitMQ.
3. Subscriber replays events, computes final counts, writes to read DB and cache with **no TTL**.
4. Sends SignalR notification.

The TTL transition is **not** automatic inside `IVoteCacheService`. It is triggered by the finalization pipeline writing final results with explicit `ttl: null`.

## Consequences

- No unnecessary cache churn for stable data.
- Fresh data during active voting.
- Immutable data cached forever after voting ends.
- Clean lifecycle alignment with poll states.
