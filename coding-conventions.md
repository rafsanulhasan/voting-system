# Coding Conventions

> **Applies to all agents**: Claude Opus (Architect), GPT Codex (Developer), Claude Sonnet (Reviewer & Test Author).
> These conventions are **mandatory** — any code that violates them must be flagged (by the Architect or Reviewer) or fixed (by the Developer).

---

## C# Language Version

- **C# 14** (latest) on **.NET 10** (`net10.0`)
- **Nullable reference types** enabled — no `null` without `?` annotation
- **Implicit usings** enabled — do not add `using System;` etc.

---

## Type Declarations

### Explicit Types — No `var`
Always use explicit types. **Never** use `var`.

**Allowed exceptions:**
- `out` variables: `if (dict.TryGetValue(key, out var value))`
- Tuple deconstruction: `var (x, y) = GetPoint();`

```csharp
// ✅ Correct
List<string> names = ["Alice", "Bob"];
PollCreated evt = new(id, name, question, now);

// ❌ Wrong
var names = new List<string> { "Alice", "Bob" };
var evt = new PollCreated(id, name, question, now);
```

### Target-Typed `new()`
Use target-typed `new()` for **all** object initialization. Never use `new ClassName(...)` on the right-hand side when the type is already declared on the left.

```csharp
// ✅ Correct
CreatePollMessage message = new(
    Id: Guid.CreateVersion7(),
    Name: command.Name,
    Question: command.Question,
    CreatedAt: timeProvider.GetUtcNow()
);

// ❌ Wrong
CreatePollMessage message = new CreatePollMessage(
    Id: Guid.CreateVersion7(),
    Name: command.Name,
    Question: command.Question,
    CreatedAt: timeProvider.GetUtcNow()
);
```

### `with` Expression for Record Mutation
Use `with` to create modified copies of records. Never manually reconstruct a record to change a value.

```csharp
// ✅ Correct — 'with' expression
PollCreated updated = original with { Name = "New Name" };
CreatePollMessage retry = message with { Id = Guid.CreateVersion7() };

// ❌ Wrong — manual reconstruction
PollCreated updated = new(original.Id, "New Name", original.Question, original.CreatedAt);
```

### Collection Expressions
Use `[]` for all collection initialization and `[..spread]` for combining collections.

```csharp
// ✅ Correct
List<string> names = ["Alice", "Bob"];
List<string> combined = [..names, "Charlie"];

// ❌ Wrong
List<string> names = new List<string> { "Alice", "Bob" };
```

---

## Classes, Records & Modifiers

### `sealed` on All Concrete Types
All concrete classes and records MUST be `sealed` unless inheritance is explicitly needed.

```csharp
public sealed record class PollCreated(...) : IDomainEvent;
public sealed class PollService : IPollService { }
```

### `record class` for Data Types
Use `record class` for DTOs, events, commands, queries, and messages.

### `private readonly` on All Fields
Every field must be `private readonly` and starts with an underscore (_) with camel case.

```csharp
private readonly IDocumentSession _session;
private readonly IFusionCache _cache;
```

### Access Modifier Hierarchy
Be maximally restrictive:

1. **`private`** — default for everything
2. **`internal`** — prefer via `[InternalsVisibleTo("VotingSystem.Tests")]` for testability
3. **`public`** — only when actually required by external consumers
4. **`protected`** — only for abstract class members intended for overriding

### Primary Constructors
Use primary constructors on **all** classes and records **EXCEPT** services and repositories:
- **Abstract services/repositories**: `protected` constructor
- **Concrete services/repositories**: `internal` constructor

```csharp
// ✅ Primary constructor (general classes/records)
public sealed record class CreatePoll(string Name, string Question) : ICommand;

// ✅ Service — no primary constructor
public abstract class BaseService
{
    protected BaseService(ILogger logger) { }
}

public sealed class PollService : IPollService
{
    internal PollService(IDocumentSession session) { }
}
```

---

## Domain Entity Rules

Domain entities MUST have:
- **Private setters** on all properties
- **Internal constructors** (not public — use `internal` to allow testing via `[InternalsVisibleTo]`)
- **Static factory methods** for creation (e.g., `Poll.Create(...)`)

```csharp
public sealed class Poll
{
    public Guid Id { get; private set; }
    public string Name { get; private set; }

    internal Poll() { }

    public static Poll Create(string name, string question)
    {
        // validation + event sourcing logic
    }
}
```

---

## ID Generation

Always use `Guid.CreateVersion7()` for new entity IDs. **Never** use `Guid.NewGuid()`.

GUIDv7 IDs are monotonic and timestamp-sortable, enabling delta replay during Redis rebuild (ADR-012).

---

## Extension Members

Use the **new extension members syntax** (C# 14). Do NOT use legacy static extension method classes.

```csharp
// ✅ C# 14 extension members
extension(TimeSpan span)
{
    public int TotalWholeMinutes => (int)span.TotalMinutes;
}

// ❌ Legacy — do not use
public static class TimeSpanExtensions
{
    public static int TotalWholeMinutes(this TimeSpan span) => (int)span.TotalMinutes;
}
```

---

## JSON Serialization

- **`System.Text.Json` ONLY** — do NOT use `Newtonsoft.Json` anywhere
- Use explicit `[JsonIgnore]` and `[JsonPropertyName]` attributes on all serialized types
- Configure `System.Text.Json` options in `Program.cs`

---

## Disposable Handling

- Use `using` / `await using` for all disposable resources
- **Exceptions:**
  - `try/finally` blocks where explicit cleanup is needed
  - Constructor-injected dependencies (lifetime managed by DI container)

---

## Async Patterns

### Always `await` Async Calls
Every async method call MUST be awaited. **No fire-and-forget.** The compiler warning `CS4014` is set to **error** to enforce this.

```csharp
// ✅ Correct — always await
await _session.SaveChangesAsync(ct);
List<Poll> polls = await _session.Query<Poll>().ToListAsync(ct);

// ❌ Wrong — fire-and-forget (CS4014 error)
_session.SaveChangesAsync(ct);
```

### Always Pass `CancellationToken`
`CancellationToken` is **required** on all async methods and MUST be forwarded to every downstream async call. Enforced by `CA2016` and `MA0040` (both **error**).

```csharp
// ✅ Correct — CancellationToken passed through
public async Task<Option<Poll>> GetPollAsync(Guid id, CancellationToken ct)
{
    Poll? poll = await _session.LoadAsync<Poll>(id, ct);
    return poll is not null ? Option<Poll>.Some(poll) : Option<Poll>.None;
}

// ❌ Wrong — missing CancellationToken
public async Task<Option<Poll>> GetPollAsync(Guid id)
{
    Poll? poll = await _session.LoadAsync<Poll>(id); // CA2016 error
    return poll is not null ? Option<Poll>.Some(poll) : Option<Poll>.None;
}
```

### `ConfigureAwait(false)` — Context-Dependent

| Project Type | Has SynchronizationContext | `ConfigureAwait(false)` | Enforced By |
|-------------|---------------------------|------------------------|-------------|
| API (`VotingSystem.ApiService`) | No | **Not needed** — omit it | CA2007=none, S3216=suggestion |
| Frontend (`VotingSystem.Web`, `VotingSystem.Web.Client`) | Yes | **Required** | CA2007=warning, MA0004=warning |
| Shared (`VotingSystem.Shared`) | Yes (used in Blazor) | **Required** | CA2007=warning, MA0004=warning |
| Tests (`VotingSystem.Tests`) | No | **Not needed** — omit it | Inherits root .editorconfig |

**Why?**
- ASP.NET Core API projects have **no SynchronizationContext**, so `.ConfigureAwait(false)` is redundant — the framework already continues on the thread pool.
- Blazor/frontend projects **have** a `SynchronizationContext` (the UI thread). Without `.ConfigureAwait(false)`, awaited continuations marshal back to the UI thread, risking deadlocks in library code.

```csharp
// ✅ API project — no ConfigureAwait needed
public async Task<Option<Poll>> GetPollAsync(Guid id, CancellationToken ct)
{
    Poll? poll = await _session.LoadAsync<Poll>(id, ct);
    return poll is not null ? Option<Poll>.Some(poll) : Option<Poll>.None;
}

// ✅ Frontend/Shared project — ConfigureAwait(false) required
public async Task<Option<Poll>> GetPollAsync(Guid id, CancellationToken ct)
{
    Poll? poll = await _session.LoadAsync<Poll>(id, ct).ConfigureAwait(false);
    return poll is not null ? Option<Poll>.Some(poll) : Option<Poll>.None;
}
```

**Enforcement via project-level `.editorconfig`:**
- Root `.editorconfig` sets CA2007=none, MA0004=none, S3216=suggestion (API default)
- `VotingSystem.Web/.editorconfig` overrides CA2007=warning, MA0004=warning, S3216=none
- `VotingSystem.Shared/.editorconfig` overrides CA2007=warning, MA0004=warning, S3216=none

### No Blocking Async Calls (Never)
Do not use `.Result`, `.Wait()`, or `.GetAwaiter().GetResult()` **anywhere** in application code.
Always make the caller async and use `await` instead. This rule applies even outside async methods to avoid deadlocks,
thread pool starvation, and hidden latency spikes. Enforced by `MA0042` and `S4462` (both **warning**).

```csharp
// ✅ Correct
List<Poll> polls = await _session.Query<Poll>().ToListAsync(ct);

// ❌ Wrong — blocking in async method (MA0042 warning)
List<Poll> polls = _session.Query<Poll>().ToListAsync(ct).Result;
```

### `[EnumeratorCancellation]` on Async Enumerables
- Use `[EnumeratorCancellation]` attribute on `IAsyncEnumerable<T>` methods
- Use `.WithCancellation(ct)` when consuming async enumerables

---

## Naming Conventions

### Casing Rules

| Element | Casing | Example |
|---------|--------|--------|
| `private` / `protected` fields | `_camelCase` (underscore prefix) | `_cacheService`, `_session` |
| Public properties | `PascalCase` | `Name`, `CreatedAt` |
| Public methods | `PascalCase` | `Apply()`, `CreatePoll()` |
| Events / Delegates | `PascalCase` | `PollCreated`, `OnVoteSubmitted` |
| Method / constructor parameters | `camelCase` | `pollId`, `userName` |
| Local variables | `camelCase` | `result`, `pollCount` |
| Constants | `PascalCase` | `MaxRetryCount` |
| Interfaces | `IPascalCase` | `IPollService` |

**Exceptions to parameter casing:**
- **Record type constructors**: Use `PascalCase` because record constructor parameters become public properties.
  ```csharp
  // ✅ PascalCase — record parameters ARE properties
  public sealed record class PollCreated(Guid Id, string Name, string Question);
  ```
- **Primary constructors on regular classes**: Use `camelCase` because they are captured as fields, not properties.
  ```csharp
  // ✅ camelCase — primary constructor params are fields
  public sealed class PollValidator(IDocumentSession session, ILogger logger);
  ```

### Type Naming
| Type | Convention | Example |
|------|-----------|---------|
| Events | Past tense | `PollCreated`, `UserVoted`, `PollEnded` |
| Commands | Imperative | `CreatePoll`, `Vote`, `EndPoll` |
| Messages | Noun + "Message" | `CreatePollMessage` |
| Notifications | Event + "Notification" | `PollCreatedNotification` |
| Handlers | Type + "Handler" | `PollHandler`, `CreatePollMessageHandler` |
| Endpoints | Feature + "Endpoint" | `CreatePollEndpoint` |
| Services | `I{Name}Service` / `{Name}Service` | `IPollService`, `PollService` |
| Cached services | `Cached{Name}Service` | `CachedPollService` |
| Cache keys | `{entity}:{id}` | `poll:{pollId}`, `vote-counts:{pollId}` |
| Tests | `MethodName_Scenario_ExpectedResult` | `VoteOnPoll_DuplicateVote_ReturnsError` |

---

## Error Handling

### Return Type Selection

| Scenario | Return Type |
|----------|-------------|
| Value may or may not exist | `Option<T>` |
| Operation succeeds or fails with known errors | `Result<T>` |
| Value may not exist AND operation may fail | `OptionalResult<T>` |
| HTTP error response | `ProblemDetails` via `Results.Problem()` |

### Rules

| Context | Approach |
|---------|----------|
| Business logic (services) | Return `Result<T>`, `Option<T>`, or `OptionalResult<T>` — NEVER throw |
| Startup/configuration | `Guard.Against.NullOrWhiteSpace()` from Ardalis |
| Endpoint boundaries | Return `ProblemDetails` via `Results.Problem()` |
| Domain validation | Return `Result<T>` with error — never throw |
| Domain errors | Define domain exception classes with status codes / `ProblemDetails` |
| Application errors | Define application exception classes with status codes / `ProblemDetails` |
| Global exception handler | Map domain/app exceptions to `ProblemDetails` responses |

**Critical rule:** NEVER use exceptions as control flow. Model all expected failures with `Result<T>` / `Option<T>`. Domain and application exceptions exist only for truly exceptional/unexpected situations and carry `ProblemDetails` metadata for the global handler.

---

## Validation

- Use **`AbstractValidator<T>`** (FluentValidation) for all command and query validation
- Wolverine integrates FluentValidation automatically via `WolverineFx.FluentValidation`

---

## Dependency Injection

### Default: Constructor Injection
Always use **constructor injection** as the default DI mechanism for services, repositories, and all non-framework classes.

```csharp
// ✅ Constructor injection (default)
public sealed class PollService : IPollService
{
    private readonly IDocumentSession _session;
    private readonly IFusionCache _cache;

    internal PollService(IDocumentSession session, IFusionCache cache)
    {
        _session = session;
        _cache = cache;
    }
}
```

### Exceptions to Constructor Injection

#### a. Method Parameter Injection — Wolverine Handlers & Routes
Wolverine handlers and HTTP endpoints use **method parameter injection**. Handlers are auto-discovered by convention — no manual DI registration.

```csharp
// ✅ Wolverine handler — method parameter injection
public static async Task Handle(
    CreatePollMessage message,
    IDocumentSession session,
    CancellationToken ct)
{
    // ...
}

// ✅ Wolverine endpoint — method parameter injection
[WolverinePost("/polls")]
public static async Task<IResult> CreatePoll(
    [FromForm] CreatePoll command,
    [FromServices] IMessageBus messageBus,
    CancellationToken ct)
{
    // ...
}
```

#### b. Method Parameter Injection — Controller Actions & Minimal APIs
ASP.NET Core controller actions and minimal API endpoints also use method parameter injection via `[FromServices]`.

```csharp
// ✅ Minimal API — method parameter injection
app.MapGet("/status", ([FromServices] IHealthCheck health) => health.Check());
```

#### c. Property Injection — Blazor Code-Behind (`.razor.cs`)
Blazor component code-behind files use `[Inject]` property injection.

```csharp
// ✅ Blazor code-behind (.razor.cs)
public sealed partial class PollList : ComponentBase
{
    [Inject] private IPollService PollService { get; set; } = default!;
    [Inject] private NavigationManager Navigation { get; set; } = default!;
}
```

#### d. `@inject` Directive — Razor Components (`.razor`)
Razor component markup files use the `@inject` directive.

```razor
@* ✅ Razor component (.razor) *@
@inject IPollService PollService
@inject NavigationManager Navigation
```

### Service Locator Anti-Pattern — Avoid `IServiceProvider`
**Do NOT inject `IServiceProvider`** to resolve services manually. This is the service locator anti-pattern and hides dependencies.

```csharp
// ❌ Service locator — do not do this
public sealed class BadService
{
    private readonly IServiceProvider _provider;
    internal BadService(IServiceProvider provider) { _provider = provider; }

    public void DoWork()
    {
        IPollService polls = _provider.GetRequiredService<IPollService>(); // hidden dependency
    }
}

// ✅ Correct — inject the dependency directly
public sealed class GoodService
{
    private readonly IPollService _polls;
    internal GoodService(IPollService polls) { _polls = polls; }
}
```

**Rare acceptable uses of `IServiceProvider`:** factory patterns where the concrete type is determined at runtime, or integration with third-party libraries that require it. Document the justification in a code comment.

### Wolverine Endpoint Conventions
- Use `[WolverinePost]` / `[WolverineGet]` — NOT `[HttpPost]` / `[HttpGet]`

---

## XML Documentation

- XML doc comments on public APIs
- `CS1591` is suppressed project-wide

---

## Prohibited Patterns

### No `this` or `base` Qualification
Never use `this.` or `base.` to qualify members. Access members directly.

```csharp
// ✅ Correct
_session.SaveChangesAsync(ct);
Name = name;

// ❌ Wrong
this._session.SaveChangesAsync(ct);
this.Name = name;
base.OnInitialized();
```

### No Full Namespace Qualification
Never use fully qualified type names. Import the namespace with a `using` directive (or `@using` in Razor).

```csharp
// ✅ Correct
using VotingSystem.ApiService.Polls.Domain;

PollCreated evt = new(id, name, question, now);

// ❌ Wrong
VotingSystem.ApiService.Polls.Domain.PollCreated evt = new(id, name, question, now);
```

### No Unused Usings
Remove all unused `using` directives. IDE/analyzer warnings for unused imports must be resolved, not suppressed.

### Global Usings for Repeated Imports
If a namespace is imported in **multiple files** across a project, move it to a `GlobalUsings.cs` file in the project root using the `global using` directive. Create the file if it does not exist.

```csharp
// ✅ GlobalUsings.cs — project root

// Global usings
global using System.Text.Json;
global using Microsoft.AspNetCore.Mvc;
global using Wolverine;
global using Wolverine.Http;
global using Marten;
global using FluentValidation;
global using LanguageExt;
global using LanguageExt.Common;
global using VotingSystem.Shared.Domain;

// Global assembly attributes
[assembly: InternalsVisibleTo("VotingSystem.Tests")]
```

**Rules:**
- One `GlobalUsings.cs` per project (`VotingSystem.ApiService/GlobalUsings.cs`, `VotingSystem.Tests/GlobalUsings.cs`, etc.)
- Include all framework-provided and commonly used namespaces (`System.*`, `Microsoft.*`, `Wolverine.*`, `Marten.*`, etc.)
- Include project-internal namespaces that appear in 3+ files
- Remove the corresponding `using` from individual files after adding to `GlobalUsings.cs`
- Keep `GlobalUsings.cs` sorted alphabetically
- Do NOT add `global using` for namespaces used in only 1–2 files
- Place **global assembly attributes** (e.g., `[InternalsVisibleTo]`) in `GlobalUsings.cs`

### AssemblyInfo.cs for Assembly Metadata
Every project MUST have an `AssemblyInfo.cs` file (in `Properties/` or project root) for assembly metadata — title, description, company, product, version, copyright, etc.

```csharp
// ✅ Properties/AssemblyInfo.cs
using System.Reflection;

[assembly: AssemblyTitle("VotingSystem.ApiService")]
[assembly: AssemblyDescription("Online voting system API")]
[assembly: AssemblyCompany("VotingSystem")]
[assembly: AssemblyProduct("VotingSystem")]
[assembly: AssemblyCopyright("Copyright © 2026")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]
```

**Separation of concerns:**
- `GlobalUsings.cs` — global usings + global attributes like `[InternalsVisibleTo]`
- `AssemblyInfo.cs` — assembly metadata (title, description, version, company, copyright)

---

## MSBuild Configuration

### `Directory.Build.props` (Solution Root)
A global `Directory.Build.props` exists at the solution root and applies to **all projects**. It sets shared properties like `LangVersion`, `ImplicitUsings`, `Nullable`, and documentation generation.

```xml
<!-- ✅ Solution root: Directory.Build.props -->
<Project>
  <PropertyGroup>
    <LangVersion>14</LangVersion>
    <ImplicitUsings>true</ImplicitUsings>
    <Nullable>enable</Nullable>

    <!-- Static Analysis Enforcement -->
    <EnforceCodeStyleInBuild>true</EnforceCodeStyleInBuild>
    <AnalysisLevel>latest-all</AnalysisLevel>
    <AnalysisMode>AllEnabledByDefault</AnalysisMode>
    <EnableNETAnalyzers>true</EnableNETAnalyzers>
    <!-- ... other shared settings -->
  </PropertyGroup>

  <ItemGroup>
    <!-- Analyzers (applied to all projects) -->
    <PackageReference Include="SonarAnalyzer.CSharp" />
    <PackageReference Include="Microsoft.CodeAnalysis.CSharp" />
    <PackageReference Include="Meziantou.Analyzer" />
  </ItemGroup>
</Project>
```

**Rules:**
- **Never modify the solution-root `Directory.Build.props`** to accommodate a single project's needs
- If a project needs to override or add properties, create a **project-level** `Directory.Build.props` in that project's root folder
- The project-level file automatically imports the solution-level one (MSBuild convention)

```xml
<!-- ✅ Project-level override: VotingSystem.Tests/Directory.Build.props -->
<Project>
  <PropertyGroup>
    <IsTestProject>true</IsTestProject>
    <NoWarn>$(NoWarn);CA1707</NoWarn>  <!-- Allow underscores in test names -->
  </PropertyGroup>
</Project>
```

### `Directory.Packages.props` (Central Package Management)
Use **Central Package Management** (CPM) to manage NuGet package versions centrally and avoid version conflicts across projects.

Create `Directory.Packages.props` at the solution root:

```xml
<!-- ✅ Solution root: Directory.Packages.props -->
<Project>
  <PropertyGroup>
    <ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>
  </PropertyGroup>
  <ItemGroup>
    <!-- Wolverine -->
    <PackageVersion Include="WolverineFx" Version="4.*" />
    <PackageVersion Include="WolverineFx.Http" Version="4.*" />
    <PackageVersion Include="WolverineFx.Marten" Version="4.*" />
    <PackageVersion Include="WolverineFx.RabbitMQ" Version="4.*" />
    <PackageVersion Include="WolverineFx.SignalR" Version="4.*" />
    <PackageVersion Include="WolverineFx.FluentValidation" Version="4.*" />

    <!-- Data & Caching -->
    <PackageVersion Include="Marten" Version="7.*" />
    <PackageVersion Include="Npgsql.EntityFrameworkCore.PostgreSQL" Version="10.*" />
    <PackageVersion Include="ZiggyCreatures.FusionCache" Version="2.*" />
    <PackageVersion Include="StackExchange.Redis" Version="2.*" />

    <!-- Utilities -->
    <PackageVersion Include="Scrutor" Version="5.*" />
    <PackageVersion Include="Ardalis.GuardClauses" Version="5.*" />
    <PackageVersion Include="LanguageExt.Core" Version="5.*" />
    <PackageVersion Include="FluentValidation" Version="11.*" />

    <!-- Testing -->
    <PackageVersion Include="NUnit" Version="4.*" />
    <PackageVersion Include="NUnit3TestAdapter" Version="4.*" />
    <PackageVersion Include="Shouldly" Version="4.*" />
    <PackageVersion Include="Bogus" Version="35.*" />
    <PackageVersion Include="bunit" Version="2.*" />
    <PackageVersion Include="Testcontainers" Version="4.*" />
    <PackageVersion Include="Testcontainers.PostgreSql" Version="4.*" />
    <PackageVersion Include="Testcontainers.Redis" Version="4.*" />
    <PackageVersion Include="Testcontainers.RabbitMq" Version="4.*" />
    <PackageVersion Include="NetArchTest.Rules" Version="1.*" />
    <PackageVersion Include="Microsoft.AspNetCore.Mvc.Testing" Version="10.*" />
  </ItemGroup>
</Project>
```

**Rules:**
- **All NuGet package versions** are declared centrally in `Directory.Packages.props`
- Individual `.csproj` files reference packages **without a `Version` attribute**:
  ```xml
  <!-- ✅ In .csproj — no Version -->
  <PackageReference Include="WolverineFx" />
  <PackageReference Include="Shouldly" />

  <!-- ❌ Wrong — version in .csproj -->
  <PackageReference Include="WolverineFx" Version="4.0.0" />
  ```
- When adding a new NuGet package, add the `<PackageVersion>` entry to `Directory.Packages.props` first, then reference it in the `.csproj`
- Keep package versions grouped by category (framework, data, utilities, testing)

---

## Static Analysis Enforcement

All coding conventions are enforced at build time via Roslyn analyzers and SonarQube. The following configuration files work together:

### Configuration Files

| File | Purpose |
|------|---------|
| `.editorconfig` | C# code style rules, naming conventions, IDE diagnostics, core CA rules |
| `.globalconfig` | Extended analyzer severities (SonarQube S-rules, Meziantou MA-rules, additional CA rules) |
| `Directory.Build.props` | Enables analyzers globally, sets `EnforceCodeStyleInBuild`, references analyzer packages |
| `Directory.Packages.props` | Central Package Management — all NuGet versions including analyzers |

### Analyzer Packages

Three analyzer packages are included in every project via `Directory.Build.props`:

| Package | Purpose |
|---------|---------|
| `SonarAnalyzer.CSharp` | SonarQube rules (S-prefixed) — code smells, bugs, security |
| `Meziantou.Analyzer` | Additional best-practice rules (MA-prefixed) — sealed enforcement, CancellationToken forwarding |
| `Microsoft.CodeAnalysis.CSharp` | Roslyn compiler diagnostics (IDE/CS-prefixed) |

### Key Rule Mappings

| Convention | Enforced By | Severity |
|-----------|-------------|----------|
| No `var` | IDE0008 | error |
| Target-typed `new()` | IDE0090 | error |
| Collection expressions | IDE0300–0305 | warning |
| `sealed` on concrete types | MA0053, CA1852 | warning |
| `private readonly` fields | IDE0044 | error |
| No `this`/`base` qualification | IDE0003, IDE0009 | error |
| File-scoped namespaces | IDE0161 | error |
| Unused usings | IDE0005, S1128 | error |
| `CancellationToken` forwarding | MA0040, CA2016 | error |
| `CancellationToken` last parameter | CA1068 | error |
| No public fields | CA1051, S1104 | error |
| Naming: `_camelCase` fields | editorconfig naming rules | error |
| Naming: `IPascalCase` interfaces | editorconfig naming rules | error |
| Naming: `PascalCase` types/members | editorconfig naming rules | error |
| File name matches type name | MA0048 | warning |
| Always `await` async calls | CS4014 | error |
| No blocking calls in async | MA0042, S4462 | warning |
| Forward `CancellationToken` | MA0040, CA2016 | error |
| `ConfigureAwait(false)` (frontend only) | CA2007, MA0004 | warning (frontend) / none (API) |
| Tests must have assertions | S2699, S3433 | error |
| No `GC.Collect()` | S1215 | error |
| SQL injection prevention | CA2100 | error |
| Cognitive complexity limit | S3776 | warning |

### Build-Time Enforcement

`Directory.Build.props` enables these properties:

```xml
<EnforceCodeStyleInBuild>true</EnforceCodeStyleInBuild>
<AnalysisLevel>latest-all</AnalysisLevel>
<AnalysisMode>AllEnabledByDefault</AnalysisMode>
<EnableNETAnalyzers>true</EnableNETAnalyzers>
```

This means:
- **All `.editorconfig` code style rules** are enforced during `dotnet build` (not just in IDE)
- **All .NET analyzers** run at their latest version with all rules enabled by default
- Severity overrides in `.editorconfig` and `.globalconfig` take precedence

### Suppressing Rules

When a legitimate suppression is needed (rare):
1. **Prefer targeted suppression** with `[SuppressMessage]` attribute + justification
2. **Never suppress globally** in `.editorconfig`/`.globalconfig` without Architect approval
3. **Document the reason** in the suppression attribute

```csharp
// ✅ Correct — targeted suppression with justification
[SuppressMessage("Design", "CA1062", Justification = "Parameter validated by Wolverine middleware")]
public static async Task Handle(CreatePollMessage message, IDocumentSession session, CancellationToken ct)
{
    // ...
}
```

---

## Quick Checklist

- [ ] Explicit types — no `var` (except allowed exceptions)
- [ ] Target-typed `new()` for all initialization
- [ ] `with` expression for record copies
- [ ] Collection expressions `[]` and `[..spread]`
- [ ] `private readonly` on all fields
- [ ] `sealed` on all concrete classes/records
- [ ] Domain: private setters, internal constructors, static factory methods
- [ ] Access modifiers maximally restrictive (`private` → `internal` → `public`)
- [ ] Primary constructors (except services/repositories)
- [ ] `System.Text.Json` only — explicit JSON attributes
- [ ] New extension members syntax (C# 14)
- [ ] `using`/`await using` for disposables
- [ ] `CancellationToken` on all async methods — forwarded to every downstream call
- [ ] Always `await` async calls — no fire-and-forget
- [ ] `.ConfigureAwait(false)` on all awaits in frontend/shared projects (not API)
- [ ] No `.Result`, `.Wait()`, `.GetAwaiter().GetResult()` in async methods
- [ ] `Guid.CreateVersion7()` — never `Guid.NewGuid()`
- [ ] `AbstractValidator<T>` for validation
- [ ] Constructor injection by default for services/repositories
- [ ] Method parameter injection in Wolverine handlers/endpoints and Minimal APIs
- [ ] `[Inject]` property injection in Blazor code-behind; `@inject` in `.razor`
- [ ] No `IServiceProvider` injection (service locator anti-pattern)
- [ ] `Option<T>` / `Result<T>` / `OptionalResult<T>` on service returns
- [ ] `ProblemDetails` for error responses
- [ ] No exceptions as control flow
- [ ] No `this` or `base` qualification
- [ ] No fully qualified type names — use `using` directives
- [ ] No unused `using` directives
- [ ] `GlobalUsings.cs` for namespaces imported in 3+ files
- [ ] `AssemblyInfo.cs` exists with assembly metadata
- [ ] Project-level `Directory.Build.props` for project-specific overrides (not solution root)
- [ ] NuGet versions centralized in `Directory.Packages.props` — no `Version` in `.csproj`
- [ ] Analyzer packages in `Directory.Build.props` (SonarAnalyzer.CSharp, Meziantou.Analyzer, Microsoft.CodeAnalysis.CSharp)
- [ ] `EnforceCodeStyleInBuild=true` in `Directory.Build.props`
- [ ] No `[SuppressMessage]` without Architect approval and justification
- [ ] Zero errors from `.editorconfig` enforced rules at build time
