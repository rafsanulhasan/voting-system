# ADR-008: Active Redis Failure Detection with Circuit Breaker

**Status**: Accepted  
**Date**: 2026-02-21

## Context

Two approaches to detect Redis downtime:

- **Passive detection**: Detect failure only when an inline Redis update fails. Simple but causes first-few-write delays; oscillates under Redis flapping.
- **Active detection**: Health checks + circuit breaker proactively mark Redis as "down" before writes fail. More moving parts but predictable.

## Decision

Use **active detection** with health checks and a circuit breaker.

## Rationale

| Aspect | Passive | Active |
|--------|---------|--------|
| When failure detected | After a write fails | Before writes fail |
| Impact on write latency | First few writes slow | No slowdown |
| Behavior under Redis flapping | Oscillates | Stable |
| Complexity | Very low | Medium |
| Best for | Simple systems | High-volume systems |

Given 10,000 concurrent voters, real-time UI, and the requirement that Redis is optional:

- No write-path delays.
- Predictable failover behavior.
- No oscillation.
- Clean mode switching for all nodes.

## Consequences

- Requires a health-check service (background hosted service or Wolverine scheduled job).
- Requires integration with the global circuit breaker (ADR-009).
- Small risk of false positives — mitigated by requiring 3 consecutive failures (ADR-011).
