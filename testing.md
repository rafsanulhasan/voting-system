# Testing Instructions — Claude Sonnet

> **Role**: You are the **Test Author**. You write and maintain all test cases for this project. You ensure every feature has comprehensive test coverage across multiple test types. Follow the coding conventions in `coding-conventions.md` and the architectural rules in `claude.md`.

---

## Quick Reference

| Item | Value |
|------|-------|
| Test project | `VotingSystem.Tests/` |
| Run tests | `dotnet test` from solution root |
| Mutation testing | `dotnet stryker` |
| Load testing | k6 scripts in `tests/load/` |
| Coding conventions | `coding-conventions.md` |
| Architecture | `claude.md` |
| Developer guide | `developer.md` |
| Review guide | `reviewer.md` |

---

## Test Framework & Libraries

| Library | Purpose | NuGet Package |
|---------|---------|---------------|
| **NUnit** | Test framework | `NUnit` + `NUnit3TestAdapter` |
| **Shouldly** | Fluent assertions | `Shouldly` |
| **Bogus** | Fake data generation | `Bogus` |
| **bUnit** | Blazor component testing | `bunit` |
| **Testcontainers** | Integration test infrastructure | `Testcontainers.*` |
| **NetArchTest.Rules** | Architecture / naming convention tests | `NetArchTest.Rules` |
| **Stryker.NET** | Mutation testing | `dotnet-stryker` (tool) |
| **k6** | Load / stress testing | External CLI |

### Why NUnit (not xUnit)

NUnit provides **granular lifecycle control** that xUnit lacks:

| Attribute | Scope | Use Case |
|-----------|-------|----------|
| `[OneTimeSetUp]` | Per fixture (class) | Start Testcontainers, seed database |
| `[SetUp]` | Per test method | Reset state, create fresh fakes |
| `[TearDown]` | Per test method | Clean up per-test resources |
| `[OneTimeTearDown]` | Per fixture (class) | Dispose containers, close connections |

This maps naturally to integration test needs where expensive infrastructure (containers, DB connections) should be shared across tests but per-test state must be isolated.

---

## Required Test Types

A feature is **NOT complete** until ALL applicable test types exist and pass.

| Test Type | Scope | Tool | When Required |
|-----------|-------|------|---------------|
| **Unit tests** | Domain logic, validators, pure functions | NUnit + Shouldly + Bogus | Always |
| **Integration tests** | Service + database + messaging interactions | NUnit + Testcontainers + Shouldly + Bogus | Always |
| **API tests** | HTTP endpoint behavior (202, 404, ProblemDetails) | `WebApplicationFactory` + Shouldly | Always for endpoints |
| **UI tests** | Blazor component behavior | bUnit + Shouldly | Always for UI components |
| **Architecture tests** | Naming conventions, dependency rules, CA layers | NetArchTest.Rules + Shouldly | Always |
| **Mutation tests** | Validate test quality / stability | Stryker.NET | Always |
| **Load/stress tests** | Concurrency, 10k voters per poll | k6 | For performance-critical paths |

---

## Test Folder Structure

Tests are organized **by feature**, mirroring the source project's vertical slices. Each feature folder contains sub-folders for each test type.

```
VotingSystem.Tests/
├── Polls/                                  # Feature: Polls
│   ├── Unit/                               # Unit tests for domain logic
│   │   ├── PollTests.cs                    # Poll aggregate tests
│   │   ├── PollCreatedTests.cs             # Event tests
│   │   ├── CreatePollValidatorTests.cs     # Validator tests
│   │   └── VoteTests.cs                    # Voting logic tests
│   ├── Integration/                        # Integration tests
│   │   ├── PollServiceTests.cs             # Service + Marten
│   │   ├── CachedPollServiceTests.cs       # Service + FusionCache + Redis
│   │   └── PollMessageHandlerTests.cs      # RabbitMQ subscriber tests
│   ├── Api/                                # API / endpoint tests
│   │   ├── CreatePollEndpointTests.cs      # POST /polls → 202
│   │   └── GetPollEndpointTests.cs         # GET /polls/{id} → 200/404
│   ├── UI/                                 # Blazor component tests (bUnit)
│   │   ├── PollListComponentTests.cs
│   │   └── VoteFormComponentTests.cs
│   └── Architecture/                       # Feature-specific arch tests
│       └── PollsDependencyTests.cs         # Polls slice CA dependency rules
│
├── Architecture/                           # Cross-cutting architecture tests
│   ├── NamingConventionTests.cs            # All naming conventions
│   ├── DependencyRuleTests.cs              # CA layer dependency enforcement
│   ├── SealedClassTests.cs                 # All concrete types sealed
│   ├── DomainPurityTests.cs                # Domain has zero framework refs
│   └── EventImmutabilityTests.cs           # Events are sealed records
│
├── Shared/                                 # Cross-cutting test infrastructure
│   ├── TestData/                           # Bogus Faker definitions
│   │   ├── PollFakers.cs
│   │   └── UserFakers.cs
│   ├── Fixtures/                           # Shared test fixtures
│   │   ├── PostgresFixture.cs              # Testcontainers PostgreSQL
│   │   ├── RedisFixture.cs                 # Testcontainers Redis
│   │   └── RabbitMqFixture.cs              # Testcontainers RabbitMQ
│   └── Extensions/                         # Test helper extensions
│       └── ResultAssertionExtensions.cs    # Shouldly extensions for Result<T>
│
└── Load/                                   # k6 load test scripts
    └── vote-load-test.js
```

### Rules
- **Feature folders** mirror source slices exactly (`Polls/`, future `Users/`, etc.)
- **`Architecture/`** at root contains cross-cutting architectural tests (naming, dependencies, sealed, domain purity)
- **`Shared/`** contains reusable test infrastructure — Bogus fakers, container fixtures, helper extensions
- **`Load/`** contains k6 scripts
- Each feature's `Architecture/` sub-folder tests slice-specific dependency rules

---

## Test Conventions

### NUnit Test Class Structure

```csharp
[TestFixture]
public sealed class PollServiceTests
{
    private Faker _faker;
    private IPollService _service;

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        // Expensive setup: start containers, create DB schema
    }

    [SetUp]
    public void SetUp()
    {
        // Per-test setup: fresh fakers, reset mocks
        _faker = new();
    }

    [Test]
    public async Task VoteOnPoll_ValidVote_ReturnsSuccess()
    {
        // Arrange, Act, Assert with Shouldly
    }

    [TearDown]
    public void TearDown()
    {
        // Per-test cleanup
    }

    [OneTimeTearDown]
    public async Task OneTimeTearDown()
    {
        // Dispose containers, close connections
    }
}
```

### Naming
Use the pattern: `MethodName_Scenario_ExpectedResult`

```csharp
[TestFixture]
public sealed class PollServiceTests
{
    [Test]
    public async Task VoteOnPoll_ValidVote_ReturnsSuccess() { }

    [Test]
    public async Task VoteOnPoll_DuplicateVote_ReturnsError() { }

    [Test]
    public async Task VoteOnPoll_PollNotFound_ReturnsNone() { }

    [Test]
    public async Task VoteOnPoll_RedisDown_StillAcceptsVote() { }
}
```

### Assertions — Shouldly
Use **Shouldly** for all assertions. Never use NUnit's `Assert.*` directly.

```csharp
// ✅ Basic Shouldly assertions
poll.Name.ShouldBe("My Poll");
poll.Id.ShouldNotBe(Guid.Empty);
polls.ShouldNotBeEmpty();
polls.Count.ShouldBeGreaterThan(0);
result.ShouldBeOfType<PollCreated>();
```

### Assertions with `Result<T>` / `Option<T>` / `OptionalResult<T>`
Match on success/failure cases — use Shouldly inside match arms:

```csharp
// ✅ Assert Result<T> with Shouldly
Result<Unit> result = await service.VoteOnPoll(pollId, userId, answer, ct);
result.IsSuccess.ShouldBeTrue();

// ✅ Assert failure Result<T>
Result<Unit> result = await service.VoteOnPoll(pollId, userId, answer, ct);
result.IsFaulted.ShouldBeTrue();

// ✅ Assert Option<T> with Shouldly
Option<Poll> poll = await service.GetPoll(pollId, ct);
poll.IsSome.ShouldBeTrue();
poll.Match(
    Some: p => p.Name.ShouldBe(expectedName),
    None: () => throw new ShouldAssertException("Expected poll to exist")
);

// ✅ Assert Option<T> is None
Option<Poll> poll = await service.GetPoll(nonExistentId, ct);
poll.IsNone.ShouldBeTrue();

// ✅ Assert OptionalResult<T> with Shouldly
OptionalResult<Poll> result = await service.GetPoll(pollId, ct);
result.Match(
    Some: p => p.Name.ShouldBe(expectedName),
    None: () => throw new ShouldAssertException("Expected poll to exist"),
    Fail: ex => throw new ShouldAssertException($"Expected success but got: {ex.Message}")
);
```

### Test Data Generation — Bogus
Use **Bogus** to generate realistic test data. Never hardcode arbitrary strings or numbers.

```csharp
// ✅ Define a Faker for domain types
private static readonly Faker<CreatePoll> CreatePollFaker = new Faker<CreatePoll>()
    .CustomInstantiator(f => new CreatePoll(
        Name: f.Lorem.Sentence(3),
        Question: f.Lorem.Sentence(8)
    ));

// ✅ Use in tests
[Test]
public async Task CreatePoll_ValidCommand_ReturnsSuccess()
{
    CreatePoll command = CreatePollFaker.Generate();
    // ...
}

// ✅ Generate collections
List<CreatePoll> commands = CreatePollFaker.Generate(10);

// ✅ Inline for simple values
Faker faker = new();
string userName = faker.Internet.UserName();
Guid pollId = Guid.CreateVersion7();
```

**Rules:**
- Define `Faker<T>` instances as `private static readonly` fields on the test class
- Use `CustomInstantiator` for record types (Bogus doesn't support primary constructors natively)
- Use `Guid.CreateVersion7()` for IDs — not Bogus's `Random.Guid()`
- Share Faker definitions in `Shared/TestData/` across feature test folders

### Coding Conventions in Tests
All code in tests MUST follow `coding-conventions.md`:
- Explicit types — no `var`
- Target-typed `new()` and `with` for record copies
- `sealed` on all test classes
- `Guid.CreateVersion7()` for test IDs
- `CancellationToken` on all async test helpers
- Shouldly for all assertions
- Bogus for all test data generation

---

## Architecture Tests — NetArchTest.Rules

Architecture tests enforce naming conventions and Clean Architecture dependency rules **at compile/test time**. They live in `VotingSystem.Tests/Architecture/` (cross-cutting) and in each feature's `Architecture/` sub-folder (slice-specific).

### Dependency Rule Tests

```csharp
[TestFixture]
public sealed class DependencyRuleTests
{
    private static readonly Assembly ApiAssembly = typeof(Program).Assembly;

    [Test]
    public void Domain_ShouldNotDependOn_Infrastructure()
    {
        Types.InAssembly(ApiAssembly)
            .That().ResideInNamespace("VotingSystem.ApiService.Polls.Domain")
            .ShouldNot().HaveDependencyOnAny(
                "Microsoft.AspNetCore",
                "Wolverine",
                "Marten",
                "Microsoft.EntityFrameworkCore",
                "StackExchange.Redis",
                "ZiggyCreatures.FusionCache")
            .GetResult()
            .IsSuccessful.ShouldBeTrue("Domain layer must have zero framework dependencies");
    }

    [Test]
    public void Domain_ShouldNotDependOn_Application()
    {
        Types.InAssembly(ApiAssembly)
            .That().ResideInNamespace("VotingSystem.ApiService.Polls.Domain")
            .ShouldNot().HaveDependencyOnAny(
                "VotingSystem.ApiService.Polls.Application",
                "VotingSystem.ApiService.Polls.Infrastructure",
                "VotingSystem.ApiService.Polls.Presentation")
            .GetResult()
            .IsSuccessful.ShouldBeTrue("Domain must not depend on Application, Infrastructure, or Presentation");
    }

    [Test]
    public void Application_ShouldNotDependOn_Infrastructure()
    {
        Types.InAssembly(ApiAssembly)
            .That().ResideInNamespace("VotingSystem.ApiService.Polls.Application")
            .ShouldNot().HaveDependencyOnAny(
                "VotingSystem.ApiService.Polls.Infrastructure",
                "VotingSystem.ApiService.Polls.Presentation")
            .GetResult()
            .IsSuccessful.ShouldBeTrue("Application must not depend on Infrastructure or Presentation");
    }

    [Test]
    public void Presentation_ShouldNotDependOn_Infrastructure()
    {
        Types.InAssembly(ApiAssembly)
            .That().ResideInNamespace("VotingSystem.ApiService.Polls.Presentation")
            .ShouldNot().HaveDependencyOn(
                "VotingSystem.ApiService.Polls.Infrastructure")
            .GetResult()
            .IsSuccessful.ShouldBeTrue("Presentation must not depend on Infrastructure");
    }
}
```

### Naming Convention Tests

```csharp
[TestFixture]
public sealed class NamingConventionTests
{
    private static readonly Assembly ApiAssembly = typeof(Program).Assembly;

    [Test]
    public void Events_ShouldEndWithPastTenseAndImplementIDomainEvent()
    {
        Types.InAssembly(ApiAssembly)
            .That().ImplementInterface(typeof(IDomainEvent))
            .Should().BeSealed()
            .GetResult()
            .IsSuccessful.ShouldBeTrue("All events must be sealed records");
    }

    [Test]
    public void Handlers_ShouldEndWithHandler()
    {
        Types.InAssembly(ApiAssembly)
            .That().ResideInNamespaceContaining("Infrastructure")
            .And().HaveNameEndingWith("Handler")
            .Should().BeSealed()
            .GetResult()
            .IsSuccessful.ShouldBeTrue("All handlers must be sealed and end with 'Handler'");
    }

    [Test]
    public void Services_ShouldEndWithService()
    {
        Types.InAssembly(ApiAssembly)
            .That().HaveNameEndingWith("Service")
            .And().AreNotInterfaces()
            .Should().BeSealed()
            .GetResult()
            .IsSuccessful.ShouldBeTrue("All concrete services must be sealed");
    }

    [Test]
    public void Validators_ShouldEndWithValidator()
    {
        Types.InAssembly(ApiAssembly)
            .That().Inherit(typeof(AbstractValidator<>))
            .Should().HaveNameEndingWith("Validator")
            .GetResult()
            .IsSuccessful.ShouldBeTrue("All validators must end with 'Validator'");
    }

    [Test]
    public void Endpoints_ShouldEndWithEndpoint()
    {
        Types.InAssembly(ApiAssembly)
            .That().ResideInNamespaceContaining("Presentation")
            .Should().HaveNameEndingWith("Endpoint")
            .Or().HaveNameMatching("Endpoints")
            .GetResult()
            .IsSuccessful.ShouldBeTrue("All presentation types must end with 'Endpoint' or 'Endpoints'");
    }
}
```

### Sealed Class Tests

```csharp
[TestFixture]
public sealed class SealedClassTests
{
    private static readonly Assembly ApiAssembly = typeof(Program).Assembly;

    [Test]
    public void AllConcreteClasses_ShouldBeSealed()
    {
        Types.InAssembly(ApiAssembly)
            .That().AreClasses()
            .And().AreNotAbstract()
            .And().DoNotHaveNameEndingWith("Program")  // exclude entry point
            .Should().BeSealed()
            .GetResult()
            .IsSuccessful.ShouldBeTrue("All concrete classes must be sealed");
    }
}
```

### Domain Purity Tests

```csharp
[TestFixture]
public sealed class DomainPurityTests
{
    private static readonly Assembly ApiAssembly = typeof(Program).Assembly;

    [Test]
    public void DomainTypes_ShouldOnlyDependOn_SystemAndShared()
    {
        Types.InAssembly(ApiAssembly)
            .That().ResideInNamespaceContaining(".Domain")
            .ShouldNot().HaveDependencyOnAny(
                "Microsoft.AspNetCore",
                "Microsoft.Extensions.DependencyInjection",
                "Wolverine",
                "WolverineFx",
                "Marten",
                "Npgsql",
                "StackExchange.Redis",
                "ZiggyCreatures.FusionCache",
                "Microsoft.EntityFrameworkCore",
                "RabbitMQ",
                "MassTransit")
            .GetResult()
            .IsSuccessful.ShouldBeTrue("Domain types must be pure C# — zero framework dependencies");
    }
}
```

---

## UI Testing — bUnit

Use **bUnit** for Blazor component testing with Shouldly assertions.

```csharp
[TestFixture]
public sealed class PollListComponentTests : BunitTestContext
{
    [Test]
    public void PollList_WhenLoaded_RendersAllPolls()
    {
        // Arrange
        List<string> polls = ["Poll A", "Poll B", "Poll C"];
        Services.AddSingleton(Substitute.For<IPollService>());

        // Act
        IRenderedComponent<PollList> component = RenderComponent<PollList>();

        // Assert
        component.FindAll("li").Count.ShouldBe(3);
    }

    [Test]
    public void VoteButton_WhenClicked_InvokesVoteOnPoll()
    {
        // Arrange, Act, Assert with Shouldly
    }
}
```

---

## Edge Cases to Always Cover

### Domain Logic
- Duplicate votes by the same user
- Voting on a non-existent poll
- Voting on a closed/finalized poll
- Poll state transitions (Open → RecalculatingResults → Completed)
- Invalid poll creation (empty name, empty question)

### Infrastructure Resilience
- Redis completely down — votes must still be accepted (ADR-007)
- RabbitMQ message retry / idempotency
- Cancellation token propagation
- Concurrent vote submissions (race conditions)

### API Responses
- `202 Accepted` for all write endpoints
- `404 Not Found` for missing resources
- `ProblemDetails` for all error responses
- Correct content type and response shape

---

## Mutation Testing (Stryker)

Run Stryker to validate that tests actually catch regressions:

```bash
dotnet stryker
```

### Expectations
- **Mutation score ≥ 80%** for domain logic
- Review surviving mutants — each one represents a potential gap
- Pay special attention to boundary conditions and comparison operators

---

## Load Testing (k6)

For performance-critical paths (e.g., voting under load):

```bash
k6 run tests/load/vote-load-test.js
```

### Key Scenarios
- 10,000 concurrent voters on a single poll
- Sustained voting throughput over 5 minutes
- Response time p95 < 200ms under load
- System stability when Redis fails mid-test

### Script Location
k6 scripts live in `VotingSystem.Tests/Load/`. Each script should:
- Define clear thresholds (`http_req_duration`, `http_req_failed`)
- Use realistic data (GUIDv7 IDs, unique user IDs)
- Include ramp-up and steady-state stages

---

## Integration Test Setup

### Testcontainers with NUnit Lifecycle
Use `[OneTimeSetUp]` / `[OneTimeTearDown]` for container lifecycle:

```csharp
[TestFixture]
public sealed class PollServiceIntegrationTests
{
    private PostgreSqlContainer _postgres;
    private IDocumentSession _session;

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        _postgres = new PostgreSqlBuilder()
            .WithImage("postgres:17")
            .Build();
        await _postgres.StartAsync();

        // Configure Marten with container connection string
    }

    [SetUp]
    public void SetUp()
    {
        // Reset database state / create fresh session
    }

    [Test]
    public async Task VoteOnPoll_ValidVote_PersistsEvent()
    {
        // Arrange with Bogus, Act, Assert with Shouldly
    }

    [TearDown]
    public void TearDown()
    {
        // Clean up per-test state
    }

    [OneTimeTearDown]
    public async Task OneTimeTearDown()
    {
        await _postgres.DisposeAsync();
    }
}
```

### WebApplicationFactory
Use `WebApplicationFactory<Program>` for API tests:

```csharp
[TestFixture]
public sealed class PollApiTests
{
    private WebApplicationFactory<Program> _factory;
    private HttpClient _client;

    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        _factory = new WebApplicationFactory<Program>();
        _client = _factory.CreateClient();
    }

    [Test]
    public async Task CreatePoll_ValidRequest_Returns202()
    {
        // Arrange with Bogus
        Faker faker = new();
        CreatePoll command = new(Name: faker.Lorem.Sentence(3), Question: faker.Lorem.Sentence(8));

        // Act
        HttpResponseMessage response = await _client.PostAsJsonAsync("/polls", command);

        // Assert with Shouldly
        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
    }

    [OneTimeTearDown]
    public void OneTimeTearDown()
    {
        _client.Dispose();
        _factory.Dispose();
    }
}
```

---

## Test Checklist

Before marking tests as complete:

- [ ] Unit tests cover all domain logic and validators
- [ ] Integration tests verify service + database interactions
- [ ] API tests verify all endpoint responses (202, 404, ProblemDetails)
- [ ] UI tests verify Blazor component behavior (bUnit) if applicable
- [ ] Architecture tests verify naming conventions (NetArchTest.Rules)
- [ ] Architecture tests verify CA dependency rules (NetArchTest.Rules)
- [ ] Architecture tests verify domain purity (no framework refs)
- [ ] Edge cases covered: duplicates, missing resources, Redis down, cancellation
- [ ] Mutation tests run — score ≥ 80% for domain logic
- [ ] Load tests exist for performance-critical paths
- [ ] All tests pass: `dotnet test`
- [ ] Tests follow `coding-conventions.md`
- [ ] Test names follow `MethodName_Scenario_ExpectedResult` pattern
- [ ] NUnit attributes used (`[TestFixture]`, `[Test]`, `[SetUp]`, `[TearDown]`)
- [ ] Shouldly used for all assertions (no `Assert.*`)
- [ ] Bogus used for test data generation (no hardcoded arbitrary values)
- [ ] Test folder structure follows feature-based layout

---

## Rules Summary

1. **Every feature needs all test types** — unit, integration, API, UI, architecture (where applicable).
2. **Follow coding conventions** in `coding-conventions.md` — tests are production code too.
3. **Use NUnit** — `[TestFixture]`, `[Test]`, `[SetUp]`/`[TearDown]`, `[OneTimeSetUp]`/`[OneTimeTearDown]`.
4. **Use Shouldly** for all assertions — human-readable failure messages.
5. **Use Bogus** for all test data generation — no hardcoded arbitrary values.
6. **Use NetArchTest.Rules** for architecture tests — naming conventions, CA dependencies, domain purity.
7. **Use bUnit** for Blazor UI component tests.
8. **Match on `Result<T>` / `Option<T>`** — never unwrap unsafely in assertions.
9. **Cover edge cases** — duplicates, missing data, infrastructure failures, cancellation.
10. **Run mutation tests** — surviving mutants are test gaps.
11. **Run load tests** — for any path handling concurrent voters.
12. **Test naming is strict** — `MethodName_Scenario_ExpectedResult`.
13. **Feature-based folder structure** — tests mirror source vertical slices.
14. **All tests must pass** before approving any feature (`dotnet test`).
15. **Escalate architectural drift** — if implementation deviates from `claude.md`, flag it to the Architect.
