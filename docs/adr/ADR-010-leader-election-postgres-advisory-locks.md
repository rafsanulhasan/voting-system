# ADR-010: Leader Election via PostgreSQL Advisory Locks

**Status**: Accepted  
**Date**: 2026-02-21

## Context

The global circuit breaker requires a single authoritative decision-maker for Redis health. Without leader election, multiple nodes might independently detect Redis failure and publish conflicting circuit-breaker messages, causing oscillation and split-brain.

Options considered:

- **PostgreSQL advisory locks** — simplest, no new infrastructure.
- **Kubernetes leader election** — best for containerized clusters, but adds K8s dependency.
- **Consul / etcd** — powerful but requires cluster management, quorum, heartbeats, TLS, monitoring.

## Decision

Use **PostgreSQL advisory locks** for leader election.

## Rationale

- PostgreSQL is already in the stack (Marten event store).
- Zero new infrastructure or operational overhead.
- Advisory locks are in-memory, fast (microseconds), and do not block normal queries.
- Automatically release if the leader node crashes.
- Marten already supports leadership patterns (`TryAdvisoryLock()`, `ILeader`).
- Wolverine scheduled jobs can be configured for leader-only execution.
- Consul/etcd would be overkill — the system has a handful of API servers, not hundreds.

## Leader Responsibilities

The elected leader node:

1. Performs Redis health checks (exponential backoff, see ADR-011).
2. Publishes `RedisCircuitBreakerOpened` on 3 consecutive failures.
3. Publishes `RedisCircuitBreakerClosed` when Redis recovers.
4. Triggers Redis rebuild jobs.

All other nodes simply subscribe.

## Consequences

- Deterministic behavior — only one node decides Redis health.
- No race conditions, no oscillation, no split-brain.
- If the leader dies, a new leader is elected automatically.
- Clean, predictable failover.
