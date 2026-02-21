# ADR-011: Exponential Backoff with Adaptive Probing

**Status**: Accepted  
**Date**: 2026-02-21

## Context

The leader node must probe Redis to detect failures and recovery. Two strategies:

- **Fixed-interval probing** (e.g., every 1 second): Simple and predictable but wastes resources during outages and adapts slowly.
- **Exponential backoff with adaptive probing**: Adjusts probe interval based on Redis behavior.

## Decision

Use **exponential backoff with adaptive probing** and require **3 consecutive failures** before opening the circuit breaker.

### Probing schedule

| Redis State | Probe Interval |
|-------------|---------------|
| Healthy | Every 1 second (fast failure detection) |
| 1st failure | 1 second |
| 2nd failure | 2 seconds |
| 3rd failure | 4 seconds → **circuit breaker opens** |
| During outage | 8s → 16s → 30s (cap) |
| Recovery detected | Reset to 1 second immediately |

### Why 3 consecutive failures

- A single Redis timeout may be a network blip.
- Two failures may be a momentary hiccup.
- Three consecutive failures strongly indicates Redis is actually down.
- Prevents false positives (GC pauses, network jitter, transient CPU spikes).
- Prevents oscillation under Redis flapping.

## Rationale

| Aspect | Fixed (1s) | Exponential Backoff |
|--------|-----------|-------------------|
| Detect failure | Always 1s | Usually < 1s |
| Load on Redis during outage | High | Very low |
| Behavior during flapping | Oscillates | Stabilizes |
| Real-world resilience | Medium | High |

## Consequences

- Faster failure detection and recovery than fixed interval.
- Less load on Redis during outages.
- No oscillation.
- More stable behavior under stress.
- Slightly more complex implementation than a fixed timer.
