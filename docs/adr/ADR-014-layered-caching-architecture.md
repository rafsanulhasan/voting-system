# ADR-014: Layered Caching Architecture

**Status**: Accepted  
**Date**: 2026-02-21

## Context

The system needs a caching strategy that supports:

- High-throughput reads (10k concurrent users).
- Transparent cache-aside pattern for repositories.
- Domain-specific caching logic (different keys, TTLs, invalidation rules for polls vs votes).
- Runtime switching between Redis and memory modes.
- Clean separation of concerns.

## Decision

Implement a **layered caching architecture** with clear responsibility boundaries:

```
Application Layer
       │
IDataRepository<T>
       │  (decorated by Scrutor)
ICachedDataRepository<T>
       │
IPollCacheService / IVoteCacheService    ← domain-specific
       │
ICacheService                            ← generic infrastructure
       │  (decorated with circuit-breaker switch)
FusionCache
       │
Redis / Memory
```

### Component responsibilities

| Layer | Interface | Responsibility |
|-------|-----------|---------------|
| Infrastructure | `ICacheService` | Generic `GetAsync<T>`, `SetAsync<T>`, `RemoveAsync`. No domain logic. Decorated with circuit-breaker wrapper. |
| Domain Cache | `IPollCacheService` | Poll-specific caching: cache keys (`poll:{id}`), TTL rules, invalidation. Injects `ICacheService`. |
| Domain Cache | `IVoteCacheService` | Vote-specific caching: cache keys (`vote-counts:{pollId}`), Redis HINCRBY, TTL rules. Injects `ICacheService`. |
| Repository | `ICachedDataRepository<T>` | Decorator over `IDataRepository<T>`. Intercepts **all get methods** — returns cached data on hit, falls back to repo on miss. **Also invalidates** relevant cache entries after any mutation. |
| Pub/Sub | `IBackplaneService` | Separate from cache. Handles invalidation broadcasts and vote update sync. Uses Redis pub/sub when healthy, RabbitMQ fallback when Redis is down. |

### Caching & invalidation

- All get methods on read repositories are cached via the decorator.
- After any mutation operation (insert, update, delete), the decorator invalidates the relevant cache entries via the domain cache service and backplane.

## Consequences

- Clean separation between infrastructure caching and domain caching logic.
- Easy to test each layer independently.
- Cache mode switching is transparent to all consumers.
- All read repository methods are cached; mutations trigger cache invalidation automatically.
- Scrutor makes decorator registration trivial.
