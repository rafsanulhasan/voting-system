# ADR-017: Poll Finalization Pipeline with Advisory Locks

**Status**: Accepted  
**Date**: 2026-02-21

## Context

When a poll ends, the system must compute final vote tallies, persist them to the read database and cache, and notify users. This must happen **exactly once** per poll, even in a multi-node deployment.

## Decision

Use a **poll-specific, transaction-scoped PostgreSQL advisory lock** (`pg_try_advisory_xact_lock`) to guarantee exactly-once finalization.

### Pipeline

```
1. Poll duration expires
        │
2. Emit PollFinished event
   State → "RecalculatingResults"
        │
3. Schedule FinalizePollResults(pollId) → RabbitMQ
        │
4. Subscriber acquires lock:
   SELECT pg_try_advisory_xact_lock(hash(pollId))
        │
   ├── Lock NOT acquired → exit
   └── Lock acquired → proceed
        │
5. Single PostgreSQL transaction:
   a. Load all VoteCasted events
   b. Compute final counts (in-memory aggregation)
   c. Write final results to Marten read DB
   d. Write final results to cache (no TTL)
   e. Update poll state → "Completed"
   f. Commit
        │
6. Publish PollResultsFinalized(pollId)
        │
7. SignalR notification → "FinalResultsReady"
```

### Why `pg_try_advisory_xact_lock` (not `pg_try_advisory_lock`)

- **Transaction-scoped**: Automatically releases when the transaction ends (commit or rollback).
- No risk of accidentally leaving hanging locks.
- No manual cleanup needed.
- The entire finalization operation runs inside one atomic transaction — the lock's lifecycle matches exactly.

### Why poll-specific locks (not a global lock)

- Multiple polls can finalize concurrently.
- No global bottleneck.
- Each poll is finalized independently.
- Uses `hash(pollId)` as the lock key.

### Poll state transitions

```
Open → RecalculatingResults → Completed
```

- `RecalculatingResults` freezes the poll: no more votes, no inline projection writes.
- UI shows "Finalizing results…" during this state.

## Consequences

- Exactly-once finalization per poll — no duplicate rebuilds or notifications.
- Multiple polls finalize in parallel.
- Atomic: read DB and cache are updated in the same transaction.
- Lock auto-releases on crash — no stuck locks.
- Final results are immutable and cached forever.
