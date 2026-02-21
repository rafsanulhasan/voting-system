# ADR-013: FusionCache Runtime Mode Switching via Decorator

**Status**: Accepted  
**Date**: 2026-02-21

## Context

API nodes must dynamically switch between Redis-backed and memory-only caching at runtime based on the global circuit breaker state. FusionCache supports `EnableDistributedCache()` / `DisableDistributedCache()` and `EnableBackplane()` / `DisableBackplane()` at runtime.

The question is where to put the switching logic:

- Inside the inline projection (projection decides whether to call Redis).
- Inside a wrapper/decorator around `ICacheService` (transparent to all consumers).

## Decision

Implement the mode switch inside a **decorator wrapper** around `ICacheService` using the **decorator pattern registered via Scrutor**.

## Rationale

- Keeps application code clean — no cache-mode checks scattered across handlers.
- Centralizes the Redis/memory switching logic in one place.
- The decorator injects the global circuit breaker state and toggles FusionCache layers transparently.
- FusionCache configuration remains untouched.
- Easy to test — mock the circuit breaker state.
- Scrutor's `Decorate<>()` makes registration trivial.

## How It Works

1. **Redis healthy** → decorator calls FusionCache normally (distributed cache + backplane active).
2. **Redis down** → decorator disables distributed cache and backplane, FusionCache uses memory only.
3. **Redis recovers** → decorator re-enables distributed cache and backplane.

All transparent to `IPollCacheService`, `IVoteCacheService`, cached repositories, and application handlers.

## Consequences

- Runtime switching is safe, thread-safe, and instant.
- No pollution of domain or application logic.
- Single point of control for cache mode.
- FusionCache handles internal consistency automatically.
