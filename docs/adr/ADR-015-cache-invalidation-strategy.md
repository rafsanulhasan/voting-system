# ADR-015: Key-Only Cache Invalidation Strategy

**Status**: Accepted  
**Date**: 2026-02-21

## Context

Cache invalidation can be:

- **Key-only**: Invalidate exactly the cache key for the changed entity (e.g., `poll:{id}`).
- **Key + related keys**: Invalidate the primary key plus dependent keys (e.g., `poll-summary:{id}`, `poll-list:active`). Requires dependency graphs.

## Decision

Use **key-only invalidation**. No cascading invalidation, no dependency graphs.

### Invalidation rules

- When a poll changes → invalidate `poll:{pollId}`.
- When vote counts change → invalidate `vote-counts:{pollId}`.

### Cache key naming convention

Strict naming convention (not a dynamic key builder — sufficient for the interview scope):

| Key Pattern | Data |
|-------------|------|
| `poll:{pollId}` | Poll read model |
| `vote-counts:{pollId}` | Live or final vote tallies |
| `poll-state:{pollId}` | Poll lifecycle state |

### Where invalidation occurs

| Source | Action |
|--------|--------|
| Domain repositories (mutations) | `PollCacheService.RemovePollAsync(id)` + `BackplaneService.PublishInvalidation(key)` |
| Event projections | Same as above — projections also trigger invalidation |
| Cached repository decorator | **Yes** — invalidates relevant cache entries after any mutation (insert/update/delete) |

## Rationale

- Simple, fast, and predictable.
- No dependency graphs or complex invalidation logic.
- Works well with Redis and FusionCache.
- Scales well for the current requirements.
- Can evolve to a key builder or related-key invalidation later if needed.

## Consequences

- One key change = one invalidation call. No over-invalidation, no under-invalidation.
- Easy to reason about, easy to debug.
- Query-based caches (lists, searches) would require a different strategy if added later.
