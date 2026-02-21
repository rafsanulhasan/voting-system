# ADR-001: Vertical Slice Architecture (VSA) for Each Module

**Status**: Accepted  
**Date**: 2026-02-21

## Context

The system has distinct bounded contexts / modules (e.g., Polls, and potentially Voters, Notifications, etc. in the future). Code can be organized by:

- **Layered architecture** — group by technical concern (all controllers together, all services together, all repositories together). Cross-cutting changes touch many folders; features are scattered.
- **Vertical Slice Architecture (VSA)** — group by feature/module. Each slice contains everything it needs: domain, application logic, infrastructure, and presentation. A change to one feature stays within one slice.

## Decision

Organize the codebase using **Vertical Slice Architecture**. Each module (bounded context) is a **self-contained vertical slice in its own separate project**.

### Current module structure

```
VotingSystem.sln
├── VotingSystem.Polls/               # Polls module (vertical slice — own project)
│   ├── Domain/                       # Aggregates, events, commands, queries
│   ├── Application/                  # Command/query handlers
│   ├── Infrastructure/               # Message handlers, event handlers, projections, repositories
│   └── Presentation/                 # Wolverine.HTTP endpoints
│
├── VotingSystem.ApiService/          # Composition root — wires all modules, hosts the API
│   └── Infrastructure/
│       ├── Database/                 # Shared DB configuration (Marten, DbContext)
│       └── Settings/                 # AppSettings
│
├── VotingSystem.Shared/              # Shared kernel — cross-cutting abstractions
│   └── Domain/
│       ├── Abstractions/             # IEvent, IDomainEvent, IMessage, IEntity
│       ├── Entities/                 # Shared base entities
│       └── ValueObjects/             # Strongly-typed IDs (PollId, VoteId, etc.)
│
├── VotingSystem.Web/                 # Blazor frontend
├── VotingSystem.Tests/               # Tests
└── docker-compose.yml
```

### Slice boundaries

| Slice / Project | Owns | Depends On |
|-----------------|------|------------|
| `VotingSystem.Polls` | Poll aggregate, vote logic, poll events, poll commands/queries, poll endpoints, poll message handlers, poll cache services, poll projections | `VotingSystem.Shared` |
| `VotingSystem.ApiService` | Composition root, DI wiring, shared infrastructure (Marten config, Redis, RabbitMQ, FusionCache) | All module projects + `VotingSystem.Shared` |
| `VotingSystem.Shared` | Base abstractions, shared value objects | Nothing (leaf dependency) |

### Why separate projects per slice

- **Enforces boundaries at compile time** — a slice cannot accidentally reference another slice's internals.
- **Independent deployability** — modules can evolve or be extracted into microservices later.
- **Clear ownership** — each project has a single responsibility: one feature/module.
- **Testability** — module tests can reference only the module project + shared.
- **Interview clarity** — demonstrates understanding of modular monolith patterns.

## Rationale

- VSA aligns naturally with CQRS + event sourcing: each command/query/event handler lives next to its domain logic.
- Wolverine's handler discovery works per-assembly — each project's handlers are auto-discovered.
- Adding a new module (e.g., `VotingSystem.Notifications`) means adding a new project, not touching existing ones.
- Reduces merge conflicts in team environments.

## Alternatives Considered

- **Layered (N-tier)**: Controllers, services, and repositories in separate folders. Rejected — feature changes span multiple layers/folders; tight horizontal coupling.
- **VSA folders within one project**: Simpler but does not enforce compile-time boundaries. Acceptable for small systems but weaker for an interview demonstration.

## Consequences

- Each module is a standalone class library project referenced by the composition root.
- New modules are added by creating a new project and registering it in `VotingSystem.ApiService`.
- Cross-module communication (if needed) happens via messaging (RabbitMQ), not direct references.
- Shared infrastructure (Marten, Redis, FusionCache) is configured once in the composition root and injected into modules.
