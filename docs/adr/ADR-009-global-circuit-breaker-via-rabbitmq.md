# ADR-009: Global Circuit Breaker Coordinated via RabbitMQ

**Status**: Accepted  
**Date**: 2026-02-21

## Context

When Redis goes down, all API nodes must switch to memory-only mode **together and instantly** to avoid:

- Split-brain vote counts.
- Nodes writing to Redis while others don't.
- Inconsistent UI updates.
- Cache divergence.

Two coordination options:

- **Option A — Redis itself**: Store circuit-breaker state in Redis and use pub/sub. Fails if Redis is fully down.
- **Option B — RabbitMQ**: Publish circuit-breaker messages via RabbitMQ. Works even if Redis is completely offline.

## Decision

Use **RabbitMQ** as the global circuit breaker coordination channel. A **single leader node** (elected via PostgreSQL advisory locks, see ADR-010) publishes:

- `RedisCircuitBreakerOpened` — all nodes switch to memory-only mode.
- `RedisCircuitBreakerClosed` — all nodes switch back to Redis-first mode.

## Rationale

- RabbitMQ is already in the architecture (Wolverine messaging).
- Works even if Redis is completely offline.
- Instant coordination across all nodes.
- No risk of split-brain.
- Wolverine makes subscribing to these messages trivial.

## Consequences

- All nodes switch modes simultaneously — no inconsistency window.
- Leader election is needed to prevent multiple nodes from publishing conflicting circuit-breaker messages (see ADR-010).
- When circuit breaker opens: `FusionCache.DisableDistributedCache()` + `FusionCache.DisableBackplane()`.
- When circuit breaker closes: re-enable distributed cache + backplane, trigger rebuild.
