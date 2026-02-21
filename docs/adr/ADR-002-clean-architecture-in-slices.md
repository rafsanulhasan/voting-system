# ADR-002: Clean Architecture Within Each Vertical Slice

**Status**: Accepted  
**Date**: 2026-02-21

## Context

Each vertical slice (module) is its own project (see ADR-001). Within a slice, code still needs internal structure. Two options:

- **Flat / feature-file** — one file per feature, no internal layers. Fast for tiny modules but degrades as complexity grows.
- **Clean Architecture layers** — separate Domain, Application, Infrastructure, and Presentation concerns within the slice. Enforces the dependency rule: inner layers never depend on outer layers.

## Decision

Apply **Clean Architecture** within each vertical slice project. Each module project contains four internal layers organized as folders (not sub-projects):

```
VotingSystem.Polls/                   # One module = one project
│
├── Domain/                           # Innermost — zero external dependencies
│   ├── Poll.cs                       # Aggregate root with Apply() methods
│   ├── Events.cs                     # PollCreated, PollStarted, UserVoted, etc.
│   ├── Commands.cs                   # CreatePoll, Vote, StartPoll, EndPoll
│   ├── Queries.cs                    # GetPoll, GetAllPolls
│   ├── Messages.cs                   # CreatePollMessage (integration)
│   └── Notifications.cs             # PollCreatedNotification, UserVotedNotification
│
├── Application/                      # Use cases — orchestrates domain logic
│   └── PollHandler.cs                # Command/query handlers
│
├── Infrastructure/                   # Outward-facing — implements interfaces
│   ├── CreatePollMessageHandler.cs   # Wolverine message subscriber
│   ├── PollCreatedEventHandler.cs    # Domain event handler
│   ├── PollStartedEventHandler.cs
│   ├── PollEndedEventHandler.cs
│   ├── UserVotedEventHandler.cs
│   └── PollHandler.cs               # Projection / read-model builder
│
└── Presentation/                     # API surface — HTTP endpoints
    ├── CreatePollEndpoint.cs         # Wolverine.HTTP endpoint
    └── Endpoints.cs                  # Additional endpoint definitions
```

### Dependency Rule

```
Presentation → Application → Domain
                    ↑
             Infrastructure
```

| Layer | Depends On | Never Depends On |
|-------|-----------|-----------------|
| **Domain** | `VotingSystem.Shared` only | Application, Infrastructure, Presentation, frameworks |
| **Application** | Domain | Infrastructure, Presentation |
| **Infrastructure** | Domain, Application, external packages (Marten, Wolverine, Redis) | Presentation |
| **Presentation** | Application (indirectly via DI) | Domain internals, Infrastructure internals |

### Layer Responsibilities

| Layer | Contains | Examples |
|-------|----------|---------|
| **Domain** | Aggregates, domain events, commands, queries, value objects, domain interfaces. Pure C# — no framework dependencies. | `Poll` aggregate, `PollCreated` event, `Vote` command |
| **Application** | Command/query handlers, application services, use-case orchestration. Depends on domain interfaces, not implementations. | `PollHandler` (handles `CreatePoll`, `GetPoll`) |
| **Infrastructure** | Message subscribers, event handlers, projections, repository implementations, external service integrations. Implements domain/application interfaces. | `CreatePollMessageHandler` (RabbitMQ subscriber), `PollCreatedEventHandler`, cached repository implementations |
| **Presentation** | HTTP endpoints, request/response DTOs, API middleware. Thin — delegates to application layer. | `CreatePollEndpoint` (Wolverine.HTTP) |

### Why folders within a project (not sub-projects per layer)

- Each slice is already its own project (ADR-001) — further splitting into 4 sub-projects per module would create excessive project sprawl.
- The dependency rule is enforced by **convention and code review**, not compile-time project boundaries.
- Folder-based layers within a single project are sufficient for a modular monolith at this scale.
- If a module grows significantly, layers can be promoted to sub-projects without changing the architecture.

## Rationale

- **Domain purity**: The domain layer has zero framework dependencies — it can be tested with plain unit tests.
- **Testability**: Application handlers can be tested by mocking infrastructure interfaces.
- **Replaceability**: Infrastructure implementations (e.g., switching from Redis to another cache) don't affect domain or application logic.
- **Interview clarity**: Demonstrates understanding of both VSA (module boundaries) and Clean Architecture (internal layer discipline) — showing they are complementary, not competing.

## Alternatives Considered

- **No internal structure**: Flat file layout within each slice. Rejected — degrades quickly as the slice grows; hard to enforce the dependency rule.
- **Onion Architecture**: Very similar to Clean Architecture. The difference is mostly naming — Clean Architecture's explicit "Use Cases" layer maps better to Wolverine command/query handlers.
- **Hexagonal Architecture**: Also similar. Ports & Adapters map well, but Clean Architecture's four-layer naming is more commonly recognized in interviews.

## Consequences

- Every module project follows the same `Domain/Application/Infrastructure/Presentation` folder convention.
- New developers can navigate any module by knowing the convention.
- Domain logic remains framework-agnostic and portable.
- The composition root (`VotingSystem.ApiService`) wires infrastructure implementations to domain interfaces via DI.
