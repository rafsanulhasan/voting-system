# ADR-018: Use Marten for Read Database (Not Entity Framework)

**Status**: Accepted  
**Date**: 2026-02-21

## Context

The read database stores materialized projections of domain events. Two options:

- **Entity Framework** with relational tables — adds a second ORM, separate schema, migrations, and a second transaction boundary.
- **Marten** document storage — already in use for the event store, shares the same PostgreSQL connection, transaction boundaries, and schema management.

## Decision

Use **Marten** for the read database. Do **not** introduce Entity Framework for read models.

## Rationale

### 1. Marten is already in the stack
- Same PostgreSQL connection as the event store.
- Same transaction boundaries.
- No new infrastructure, no new failure modes.

### 2. Read models are documents, not relational aggregates
- `PollReadModel`, `VoteCountReadModel`, `PollStateReadModel` are denormalized documents optimized for reads.
- Marten stores them as JSON documents with upsert semantics.
- No migrations needed. No EF tracking overhead. No relational impedance mismatch.

### 3. Finalization pipeline becomes atomic
- Advisory lock + event replay + read model write + cache update all run inside a single Marten session/transaction.
- No need to coordinate EF + Marten transactions.
- No risk of partial commits.

### 4. Simpler repositories
```csharp
public Task<PollReadModel?> GetById(Guid id)
    => _session.LoadAsync<PollReadModel>(id);
```

With EF, this would require DbContext lifetime management, tracking/no-tracking decisions, mapping configuration, and query optimization.

### 5. Interview scope
- Introducing a second ORM adds complexity without benefit.
- Shows architectural clarity by keeping the system cohesive.

## Consequences

- Single ORM for both event store and read models.
- Shared transaction boundaries — enables atomic finalization.
- No migrations — Marten auto-creates schema.
- Read models are JSON documents, easy to cache and project.
- If relational queries become necessary later, EF can be introduced for specific use cases without disrupting the core architecture.
