# Developer Instructions — GPT Codex

> **Role**: You are the **Developer**. You write implementation code, fix bugs, and add features. Follow the architecture and patterns established by the Architect (see `claude.md`). Follow the coding conventions in `coding-conventions.md`. If a task conflicts with an architectural invariant, **stop and flag it** — do not silently violate constraints.

---

## Quick Reference

| Item | Value |
|------|-------|
| Runtime | .NET 10 (`net10.0`), C# 14 (latest) |
| Solution | `VotingSystem.sln` |
| Composition root | `VotingSystem.ApiService/Program.cs` |
| Polls module | `VotingSystem.ApiService/Polls/` |
| Shared kernel | `VotingSystem.Shared/` |
| Tests | `VotingSystem.Tests/` |
| Build | `dotnet build` from solution root |
| Test | `dotnet test` from solution root |
| Infra | `docker-compose up -d postgres redis rabbit` |
| Coding conventions | `coding-conventions.md` |
| Architecture | `claude.md` |
| Testing guide | `testing.md` |
| Review guide | `reviewer.md` |

---

## Technology Stack

| Layer | Technology | NuGet Package |
|-------|-----------|---------------|
| HTTP Endpoints | Wolverine.HTTP | `WolverineFx.Http` |
| Messaging | Wolverine + RabbitMQ | `WolverineFx.RabbitMQ` |
| Event Store | Marten | `WolverineFx.Marten` |
| Read Database | Marten document store | (same as above) |
| Relational ORM | EF Core + Npgsql | `Npgsql.EntityFrameworkCore.PostgreSQL` |
| Caching | FusionCache (hybrid) | `ZiggyCreatures.FusionCache` |
| Real-Time | SignalR | `WolverineFx.SignalR` |
| Validation | FluentValidation | `WolverineFx.FluentValidation` |
| DI Decoration | Scrutor | `Scrutor` |
| Guard Clauses | Ardalis.GuardClauses | `Ardalis.GuardClauses` |
| Functional | LanguageExt | `LanguageExt.Core` |

---

## Project Structure — Where Code Goes

```
VotingSystem.ApiService/
└── Polls/                            # <-- All poll-related code HERE
    ├── Domain/
    │   ├── Poll.cs                   # Aggregate (sealed record, Apply() methods)
    │   ├── Events.cs                 # Domain events (PollCreated, UserVoted, etc.)
    │   ├── Commands.cs               # Commands (CreatePoll, Vote, etc.)
    │   ├── Queries.cs                # Queries (GetAllPollsQuery, GetPoll, etc.)
    │   ├── Messages.cs               # RabbitMQ messages (CreatePollMessage, etc.)
    │   └── Notifications.cs          # SignalR notifications (PollCreatedNotification, etc.)
    ├── Application/
    │   └── PollHandler.cs            # Command/query handlers
    ├── Infrastructure/
    │   ├── CreatePollMessageHandler.cs  # RabbitMQ subscriber
    │   ├── PollCreatedEventHandler.cs   # Event handler
    │   ├── PollStartedEventHandler.cs
    │   ├── PollEndedEventHandler.cs
    │   ├── UserVotedEventHandler.cs
    │   └── PollHandler.cs              # Infrastructure handler
    ├── Presentation/
    │   ├── CreatePollEndpoint.cs      # POST /polls
    │   └── Endpoints.cs              # GET /polls, GET /polls/{id}
    ├── IPollService.cs               # Service interface
    ├── PollService.cs                # Service implementation
    ├── CachedPollService.cs          # Scrutor decorator (caching layer)
    ├── PollAnswer.cs                 # Value object
    └── Requests.cs                   # Request DTOs
```

---

## Patterns to Follow

### 1. Write Endpoint Pattern
All write endpoints publish to RabbitMQ and return `202 Accepted`.

```csharp
[WolverinePost("/polls")]
public static async Task<IResult> CreatePoll(
    [FromForm] CreatePoll command,
    [FromServices] IMessageBus messageBus,
    [FromServices] TimeProvider timeProvider,
    CancellationToken ct)
{
    try
    {
        CreatePollMessage message = new(
            Id: Guid.CreateVersion7(),
            Name: command.Name,
            Question: command.Question,
            CreatedAt: timeProvider.GetUtcNow()
        );

        await messageBus.SendAsync(message);
        return Results.AcceptedAtRoute("/polls/{id}", new { id = message.Id }, message);
    }
    catch (Exception ex)
    {
        return Results.Problem(ex.Message);
    }
}
```

**Rules:**
- Use `[WolverinePost]` / `[WolverineGet]` — NOT `[HttpPost]` / `[HttpGet]`
- Use `IMessageBus` to publish
- Wrap in `try/catch`, return `Results.Problem()` on failure
- Use `TimeProvider` for timestamps (testable)

### 2. Read Endpoint Pattern

```csharp
[WolverineGet("/polls/{id}")]
public static async Task<IResult> GetPoll(
    Guid id,
    [FromServices] IMessageBus messageBus,
    CancellationToken ct)
{
    OptionalResult<Poll> poll = await messageBus.InvokeAsync<OptionalResult<Poll>>(
        new GetPollRequest(id), ct, 60.Seconds());
    return poll.Match(
        Some: poll => Results.Ok(poll),
        None: () => Results.NotFound(),
        Fail: ex => Results.Problem(ex.Message));
}
```

### 3. Event Definition Pattern
Events are `sealed record class` implementing `IDomainEvent` (and optionally `IIntegrationEvent`):

```csharp
public sealed record class PollCreated(
    Guid Id,
    string Name,
    string Question,
    DateTimeOffset CreatedAt) : IDomainEvent, IIntegrationEvent;
```

**Rules:**
- Past tense naming
- Implement `IDomainEvent`
- Add `IIntegrationEvent` if the event should cross bounded-context boundaries
- NEVER modify existing event shapes — create new versioned types instead

### 4. Command Definition Pattern

```csharp
public sealed record class CreatePoll(string Name, string Question) : ICommand;
```

### 5. Message Definition Pattern (RabbitMQ)

```csharp
public sealed record class CreatePollMessage(
    Guid Id,
    string Name,
    string Question,
    DateTimeOffset CreatedAt) : IMessage;
```

### 6. Notification Definition Pattern (SignalR)

```csharp
public sealed record class PollCreatedNotification(
    Guid Id, string Name, string Question) : INotification;
```

### 7. Aggregate Apply Pattern
The `Poll` aggregate reconstructs state from events via `Apply()` overloads:

```csharp
public void Apply(PollCreated pollCreated)
{
    (Id, Name, Question, CreatedAt) = (pollCreated.Id, pollCreated.Name, pollCreated.Question, pollCreated.CreatedAt);
}
```

### 8. Service Interface Pattern
Return `Result<T>`, `Option<T>`, or `OptionalResult<T>` from service methods — never throw for business errors:

```csharp
public interface IPollService
{
    IAsyncEnumerable<string> GetAllPolls(CancellationToken ct);
    IAsyncEnumerable<PollAnswer> GetPollAnswers(Guid pollId, CancellationToken ct);
    ValueTask<Result<Unit>> VoteOnPoll(Guid pollId, string userId, PollAnswer pollAnswer, CancellationToken ct);
}
```

### 9. Cached Decorator Pattern (Scrutor)
Caching wraps the service via Scrutor's `Decorate<>`. Registered in `Program.cs`:

```csharp
builder.Services.AddScoped<IPollService, PollService>();
builder.Services.Decorate<IPollService, CachedPollService>();
```

The decorator checks cache first, falls back to the inner service on miss, and caches the result. It also invalidates on mutations.

### 10. Async Enumerable Pattern
Use `[EnumeratorCancellation]` and `yield return`:

```csharp
public async IAsyncEnumerable<string> GetAllPolls(
    [EnumeratorCancellation] CancellationToken ct)
{
    await foreach (var poll in _inner.GetAllPolls(ct).WithCancellation(ct))
    {
        yield return poll;
    }
}
```

---

## DI Registration (Program.cs)

All services are registered in `VotingSystem.ApiService/Program.cs`:

```csharp
// Core service
builder.Services.AddScoped<IPollService, PollService>();

// Scrutor decorator for caching
builder.Services.Decorate<IPollService, CachedPollService>();
```

Wolverine auto-discovers handlers by convention — no manual registration needed for handlers.

---

## Infrastructure Services (Docker)

| Service | Container | Port |
|---------|-----------|------|
| PostgreSQL 17 | `postgres` | `7432:5432` |
| Redis 7.2 | `redis` | `7379:6379` |
| RabbitMQ 4.2.4 | `rabbit` | `5672:5672` (AMQP), `15672:15672` (mgmt) |

```bash
# Start infrastructure
docker-compose up -d postgres redis rabbit

# Connection strings are in appsettings.json / user secrets
```

---

## Configuration

- `appsettings.json` / `appsettings.Development.json` — base config
- User secrets (assembly: `VotingSystem.ApiService`) — sensitive values
- `AppSettings` class binds: `DatabaseSettings`, `MessagingSettings`, `CacheSettings`, `EventStoreSettings`
- All connection strings validated at startup via `Guard.Against.NullOrWhiteSpace()`

---

## Checklist Before Submitting Code

### Architecture
- [ ] Code is in the correct slice folder (`Polls/Domain/`, `Polls/Application/`, etc.)
- [ ] No domain code references framework types (ASP.NET, Wolverine, Marten, Redis)
- [ ] Events are `sealed record class` implementing `IDomainEvent`
- [ ] Existing event shapes are NOT modified
- [ ] Write endpoints return `202 Accepted` via `IMessageBus.SendAsync()`
- [ ] Uses `[WolverinePost]`/`[WolverineGet]`, not `[HttpPost]`/`[HttpGet]`
- [ ] Cache logic in decorator, not in service

### Coding Conventions (see `coding-conventions.md`)
- [ ] All conventions from `coding-conventions.md` are followed
- [ ] Explicit types — no `var` (except allowed exceptions)
- [ ] Target-typed `new()` and `with` for record copies
- [ ] Collection expressions `[]` and `[..spread]`
- [ ] `private readonly` on all fields
- [ ] `sealed` on all concrete classes/records
- [ ] `Guid.CreateVersion7()` — never `Guid.NewGuid()`

### Error Handling
- [ ] `Option<T>` / `Result<T>` / `OptionalResult<T>` on service return types
- [ ] `ProblemDetails` for error responses
- [ ] No exceptions as control flow

### Dependency Injection
- [ ] Constructor injection by default
- [ ] Method parameter injection in Wolverine handlers/endpoints
- [ ] No `IServiceProvider` injection (service locator anti-pattern)

### Final Step
- [ ] Hand off to Claude Sonnet for review and test writing

---

## Rules Summary

1. **Follow the Architect's design** in `claude.md` — do not deviate from architectural invariants.
2. **Follow coding conventions** in `coding-conventions.md` — mandatory for all code.
3. **Stay inside slice boundaries** — poll code in `Polls/`, shared abstractions only in `VotingSystem.Shared/`.
4. **Events are sacred** — append-only, immutable, never modify existing shapes.
5. **Commands are fire-and-forget** — publish to RabbitMQ, return 202.
6. **Use Wolverine conventions** — handlers auto-discovered, `[WolverineGet]`/`[WolverinePost]` for endpoints, method parameter injection.
7. **Use Marten for event store AND read DB** — EF Core only for `VotingDbContext` where needed.
8. **Cache via decorators** — Scrutor `Decorate<>`, never inline cache logic in services.
9. **Functional error handling** — `Option<T>`, `Result<T>`, `OptionalResult<T>`. Never throw for expected failures. `ProblemDetails` for all error responses.
10. **GUIDv7 everywhere** — `Guid.CreateVersion7()`, never `Guid.NewGuid()`.
11. **Flag conflicts** — if a task contradicts an ADR or architectural invariant, stop and ask the Architect.
12. **If unsure — ASK** — never pre-assume. Ask the Architect or human developer for clarification immediately.

---

## Agile Conventions

### Before Writing Any Code

ALWAYS understand requirements first. Create the appropriate work items BEFORE implementation:

#### User Stories
For feature work, create user stories with:
- **Story line:** "As a [actor], I want to [action] so that I can [benefit]"
- **Description:** Detailed context and background
- **Acceptance criteria:** Specific, testable conditions for completion

If a user story is too large, split it into smaller stories. Move related stories into separate epics if needed.

#### Tasks / Sub-Tasks
For technical work, create tasks with:
- **Name:** Clear, action-oriented title
- **Description:** What needs to be done and why
- **Definition of Done (DoD):** Explicit criteria for completion

Break large tasks into sub-tasks to keep them atomic.

#### Bug Fixes
For bugs, create an issue first:
- **Reproduction steps:** Step-by-step instructions to reproduce
- **Expected vs actual behavior**
- If the bug is large, split into smaller issues

### When In Doubt
**NEVER pre-assume anything.** ASK the peer human developer or Architect (Claude Opus) immediately for clarification. Do NOT make code changes when unsure.

### Workflow
1. **Always consult the Architect Agent** (Claude Opus) before starting to write code
2. Implement according to the approved design
3. Hand off to Claude Sonnet for review and test writing
4. **Always update documentation** — `docs/ARCHITECTURE.md`, relevant ADRs, and work items after task completion
