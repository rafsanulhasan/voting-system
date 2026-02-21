# Architecture Decision Records

This directory contains the Architecture Decision Records (ADRs) for the Voting System.

| ADR | Title | Status |
|-----|-------|--------|
| [ADR-001](ADR-001-vertical-slice-architecture.md) | Vertical Slice Architecture (VSA) for Each Module | Accepted |
| [ADR-002](ADR-002-clean-architecture-in-slices.md) | Clean Architecture Within Each Vertical Slice | Accepted |
| [ADR-003](ADR-003-event-driven-architecture.md) | Event-Driven Architecture: Async Messaging + Event Sourcing (No Streaming) | Accepted |
| [ADR-004](ADR-004-inline-vs-async-projections.md) | Inline vs Async Projections | Accepted |
| [ADR-005](ADR-005-redis-update-after-commit.md) | Redis Update After Event-Store Transaction Commit | Accepted |
| [ADR-006](ADR-006-redis-as-volatile-tally-buffer.md) | Redis as Volatile Live Tally Buffer | Accepted |
| [ADR-007](ADR-007-accept-votes-without-redis.md) | Accept Votes Even If Redis Is Down | Accepted |
| [ADR-008](ADR-008-active-redis-failure-detection.md) | Active Redis Failure Detection with Circuit Breaker | Accepted |
| [ADR-009](ADR-009-global-circuit-breaker-via-rabbitmq.md) | Global Circuit Breaker Coordinated via RabbitMQ | Accepted |
| [ADR-010](ADR-010-leader-election-postgres-advisory-locks.md) | Leader Election via PostgreSQL Advisory Locks | Accepted |
| [ADR-011](ADR-011-exponential-backoff-adaptive-probing.md) | Exponential Backoff with Adaptive Probing | Accepted |
| [ADR-012](ADR-012-redis-rebuild-strategy.md) | Redis Rebuild Strategy (Delta Replay with GUIDv7) | Accepted |
| [ADR-013](ADR-013-fusioncache-runtime-switching.md) | FusionCache Runtime Mode Switching via Decorator | Accepted |
| [ADR-014](ADR-014-layered-caching-architecture.md) | Layered Caching Architecture | Accepted |
| [ADR-015](ADR-015-cache-invalidation-strategy.md) | Key-Only Cache Invalidation Strategy | Accepted |
| [ADR-016](ADR-016-ttl-strategy.md) | TTL Strategy for Polls and Vote Counts | Accepted |
| [ADR-017](ADR-017-poll-finalization-pipeline.md) | Poll Finalization Pipeline with Advisory Locks | Accepted |
| [ADR-018](ADR-018-marten-for-read-database.md) | Use Marten for Read Database (Not Entity Framework) | Accepted |
