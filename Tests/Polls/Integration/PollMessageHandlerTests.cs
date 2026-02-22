using System.Diagnostics.CodeAnalysis;

using JasperFx;

using Marten;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;

using Testcontainers.PostgreSql;

using VotingSystem.Modules.Poll.Domain;
using VotingSystem.Modules.Poll.Infrastructure;
using VotingSystem.Shared.Domain.ValueObjects;
using VotingSystem.Tests.Shared.TestData;

using Wolverine;
using Wolverine.Http;
using Wolverine.Http.CodeGen;
using Wolverine.Marten;
using Wolverine.Middleware;

namespace VotingSystem.Tests.Polls.Integration;

/// <summary>
/// No-op stub handlers for domain events emitted by Poll message handlers.
/// These allow the Wolverine outbox to route events to a local queue without
/// requiring real downstream event processors during integration tests.
/// </summary>
[SuppressMessage("Design", "CA1515:Consider making public types internal",
    Justification = "Wolverine requires handler types to be public (IncludeType validation).")]
public sealed class PollEventStubHandlers
{
    public static Task Handle(PollCreated _) => Task.CompletedTask;
    public static Task Handle(PollCreatedNotification _) => Task.CompletedTask;
    public static Task Handle(PollUpdated _) => Task.CompletedTask;
    public static Task Handle(PollDeleted _) => Task.CompletedTask;
}

/// <summary>
/// Integration tests for <see cref="CreatePollMessageHandler"/>.
/// Uses a real Wolverine host backed by Testcontainers PostgreSQL.
/// IMartenOutbox is real — backed by PostgreSQL — no mocking whatsoever.
/// </summary>
[TestFixture]
internal sealed class CreatePollMessageHandlerTests
{
    private PostgreSqlContainer _postgres = null!;
    private IHost _host = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        _postgres = new PostgreSqlBuilder("postgres:17-alpine")
            .WithDatabase("voting_create_test")
            .WithUsername("postgres")
            .WithPassword("postgres")
            .Build();

        await _postgres.StartAsync();

        _host = new HostBuilder()
            .ConfigureServices((_, services) =>
            {
                services.AddMarten(x =>
                {
                    x.Connection(_postgres.GetConnectionString());
                    x.Events.AddEventTypes(
                    [
                        typeof(PollCreated), typeof(PollStarted), typeof(PollEnded),
                        typeof(PollUpdated), typeof(PollDeleted), typeof(PollAnswersAdded)
                    ]);
                    x.Schema.For<PollCrudReadModel>();
                    x.AutoCreateSchemaObjects = AutoCreate.All;
                })
                .IntegrateWithWolverine();
            })
            .UseWolverine(opts =>
            {
                opts.CodeGeneration.AddContinuationStrategy<ProblemDetailsContinuationPolicy>();

                // Route all outbound messages from handlers to local queues so no
                // external transport (RabbitMQ) is required during integration tests.
                opts.LocalQueueFor<PollCreated>();
                opts.LocalQueueFor<PollCreatedNotification>();
                opts.LocalQueueFor<PollUpdated>();
                opts.LocalQueueFor<PollDeleted>();

                // Use IncludeType (not IncludeAssembly) so that static handler classes are
                // explicitly registered; IncludeAssembly skips static types when conventional
                // discovery is disabled because TypeClassification.Concretes excludes them.
                opts.Discovery
                    .DisableConventionalDiscovery()
                    .IncludeType(typeof(CreatePollMessageHandler))
                    .IncludeType<PollEventStubHandlers>();
            })
            .Build();

        await _host.StartAsync();
    }

    [OneTimeTearDown]
    public async Task OneTimeTearDown()
    {
        await _host.StopAsync();
        _host.Dispose();
        await _postgres.DisposeAsync();
    }

    // ── Validate ──────────────────────────────────────────────────────────

    [Test]
    public async Task Validate_WhenPollDoesNotExist_ReturnsNoProblems()
    {
        CreatePollMessage message = PollFakers.CreatePollMessageFaker.Generate();
        IDocumentStore store = _host.Services.GetRequiredService<IDocumentStore>();
        await using IDocumentSession session = store.LightweightSession();

        ProblemDetails result = await CreatePollMessageHandler.Validate(message, session, CancellationToken.None);

        result.ShouldBe(WolverineContinue.NoProblems);
    }

    [Test]
    public async Task Validate_WhenPollAlreadyExistsBySameName_ReturnsConflict()
    {
        CreatePollMessage original = PollFakers.CreatePollMessageFaker.Generate();
        IDocumentStore store = _host.Services.GetRequiredService<IDocumentStore>();

        await using (IDocumentSession seedSession = store.LightweightSession())
        {
            PollCreated seedEvent = new(original.Id, original.Name, original.Question, original.CreatedAt);
            seedSession.Events.StartStream<Poll>(original.Id, [seedEvent]);
            await seedSession.SaveChangesAsync();
        }

        CreatePollMessage duplicate = original with { Id = PollId.New() };
        await using IDocumentSession session = store.LightweightSession();

        ProblemDetails result = await CreatePollMessageHandler.Validate(duplicate, session, CancellationToken.None);

        result.Status.ShouldBe(StatusCodes.Status302Found);
    }

    // ── Handle ────────────────────────────────────────────────────────────

    [Test]
    public async Task Handle_WithValidMessage_StartsEventStreamAndPersistsToPostgres()
    {
        CreatePollMessage message = PollFakers.CreatePollMessageFaker.Generate();
        IMessageBus bus = _host.Services.GetRequiredService<IMessageBus>();

        // InvokeAsync runs the full Wolverine handler pipeline:
        // 1. Validate() is called (poll does not exist yet — passes)
        // 2. Handle() is called with a real IMartenOutbox backed by PostgreSQL
        // 3. Event is appended + outbox messages stored in the same Marten transaction
        await bus.InvokeAsync(message);

        IDocumentStore store = _host.Services.GetRequiredService<IDocumentStore>();
        await using IQuerySession querySession = store.QuerySession();

        // AggregateStreamAsync<Poll> is avoided here: for aggregates with a strong-typed
        // identity (PollId ≠ Guid), Marten's internal SetIdentityFromGuid on EventMapping<T>
        // always throws NotImplementedException. Instead, verify the event stream directly.
        IReadOnlyList<JasperFx.Events.IEvent> events = await querySession.Events.FetchStreamAsync((Guid)message.Id);

        events.ShouldNotBeEmpty();
        PollCreated? created = events.Select(e => e.Data).OfType<PollCreated>().FirstOrDefault();
        created.ShouldNotBeNull();
        created.Name.ShouldBe(message.Name);
        created.Question.ShouldBe(message.Question);
    }
}

/// <summary>
/// Integration tests for <see cref="UpdatePollMessageHandler"/>.
/// </summary>
[TestFixture]
internal sealed class UpdatePollMessageHandlerTests
{
    private PostgreSqlContainer _postgres = null!;
    private IHost _host = null!;
    private Faker _faker = new();

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        _postgres = new PostgreSqlBuilder("postgres:17-alpine")
            .WithDatabase("voting_update_test")
            .Build();

        await _postgres.StartAsync();

        _host = new HostBuilder()
            .ConfigureServices((_, services) =>
            {
                services.AddMarten(x =>
                {
                    x.Connection(_postgres.GetConnectionString());
                    x.Events.AddEventTypes(
                    [
                        typeof(PollCreated), typeof(PollStarted), typeof(PollEnded),
                        typeof(PollUpdated), typeof(PollDeleted), typeof(PollAnswersAdded)
                    ]);
                    x.AutoCreateSchemaObjects = AutoCreate.All;
                })
                .IntegrateWithWolverine();
            })
            .UseWolverine(opts =>
            {
                opts.CodeGeneration.AddContinuationStrategy<ProblemDetailsContinuationPolicy>();

                opts.LocalQueueFor<PollCreated>();
                opts.LocalQueueFor<PollCreatedNotification>();
                opts.LocalQueueFor<PollUpdated>();
                opts.LocalQueueFor<PollDeleted>();

                opts.Discovery
                    .DisableConventionalDiscovery()
                    .IncludeType(typeof(UpdatePollMessageHandler))
                    .IncludeType<PollEventStubHandlers>();
            })
            .Build();

        await _host.StartAsync();
    }

    [SetUp]
    public void SetUp() => _faker = new();

    [OneTimeTearDown]
    public async Task OneTimeTearDown()
    {
        await _host.StopAsync();
        _host.Dispose();
        await _postgres.DisposeAsync();
    }

    private async Task<PollId> SeedPollAsync()
    {
        CreatePollMessage msg = PollFakers.CreatePollMessageFaker.Generate();
        IDocumentStore store = _host.Services.GetRequiredService<IDocumentStore>();
        await using IDocumentSession session = store.LightweightSession();
        PollCreated @event = new(msg.Id, msg.Name, msg.Question, msg.CreatedAt);
        session.Events.StartStream<Poll>(msg.Id, [@event]);
        await session.SaveChangesAsync();
        return msg.Id;
    }

    // ── Validate ──────────────────────────────────────────────────────────

    [Test]
    public async Task Validate_WhenPollExists_ReturnsNoProblems()
    {
        PollId pollId = await SeedPollAsync();
        UpdatePollMessage message = new(pollId, _faker.Lorem.Sentence(3), _faker.Lorem.Sentence(8), DateTimeOffset.UtcNow);
        IDocumentStore store = _host.Services.GetRequiredService<IDocumentStore>();
        await using IDocumentSession session = store.LightweightSession();

        ProblemDetails result = await UpdatePollMessageHandler.Validate(message, session, CancellationToken.None);

        result.ShouldBe(WolverineContinue.NoProblems);
    }

    [Test]
    public async Task Validate_WhenPollNotFound_Returns404()
    {
        UpdatePollMessage message = new(PollId.New(), _faker.Lorem.Sentence(3), _faker.Lorem.Sentence(8), DateTimeOffset.UtcNow);
        IDocumentStore store = _host.Services.GetRequiredService<IDocumentStore>();
        await using IDocumentSession session = store.LightweightSession();

        ProblemDetails result = await UpdatePollMessageHandler.Validate(message, session, CancellationToken.None);

        result.Status.ShouldBe(StatusCodes.Status404NotFound);
    }

    // ── Handle ────────────────────────────────────────────────────────────

    [Test]
    public async Task Handle_WithValidMessage_AppendsUpdateEventAndPersistsToPostgres()
    {
        PollId pollId = await SeedPollAsync();
        string newName = _faker.Lorem.Sentence(3);
        string newQuestion = _faker.Lorem.Sentence(8);
        UpdatePollMessage message = new(pollId, newName, newQuestion, DateTimeOffset.UtcNow);
        IMessageBus bus = _host.Services.GetRequiredService<IMessageBus>();

        await bus.InvokeAsync(message);

        IDocumentStore store = _host.Services.GetRequiredService<IDocumentStore>();
        await using IQuerySession querySession = store.QuerySession();

        // AggregateStreamAsync<Poll> is avoided — see CreatePollMessageHandlerTests for explanation.
        IReadOnlyList<JasperFx.Events.IEvent> events = await querySession.Events.FetchStreamAsync((Guid)pollId);

        events.ShouldNotBeEmpty();
        PollUpdated? updated = events.Select(e => e.Data).OfType<PollUpdated>().FirstOrDefault();
        updated.ShouldNotBeNull();
        updated.Name.ShouldBe(newName);
        updated.Question.ShouldBe(newQuestion);
    }
}

/// <summary>
/// Integration tests for <see cref="DeletePollMessageHandler"/>.
/// </summary>
[TestFixture]
internal sealed class DeletePollMessageHandlerTests
{
    private PostgreSqlContainer _postgres = null!;
    private IHost _host = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        _postgres = new PostgreSqlBuilder("postgres:17-alpine")
            .WithDatabase("voting_delete_test")
            .Build();

        await _postgres.StartAsync();

        _host = new HostBuilder()
            .ConfigureServices((_, services) =>
            {
                services.AddMarten(x =>
                {
                    x.Connection(_postgres.GetConnectionString());
                    x.Events.AddEventTypes(
                    [
                        typeof(PollCreated), typeof(PollStarted), typeof(PollEnded),
                        typeof(PollUpdated), typeof(PollDeleted), typeof(PollAnswersAdded)
                    ]);
                    x.AutoCreateSchemaObjects = AutoCreate.All;
                })
                .IntegrateWithWolverine();
            })
            .UseWolverine(opts =>
            {
                opts.CodeGeneration.AddContinuationStrategy<ProblemDetailsContinuationPolicy>();

                opts.LocalQueueFor<PollCreated>();
                opts.LocalQueueFor<PollCreatedNotification>();
                opts.LocalQueueFor<PollUpdated>();
                opts.LocalQueueFor<PollDeleted>();

                opts.Discovery
                    .DisableConventionalDiscovery()
                    .IncludeType(typeof(DeletePollMessageHandler))
                    .IncludeType<PollEventStubHandlers>();
            })
            .Build();

        await _host.StartAsync();
    }

    [OneTimeTearDown]
    public async Task OneTimeTearDown()
    {
        await _host.StopAsync();
        _host.Dispose();
        await _postgres.DisposeAsync();
    }

    private async Task<PollId> SeedPollAsync()
    {
        CreatePollMessage msg = PollFakers.CreatePollMessageFaker.Generate();
        IDocumentStore store = _host.Services.GetRequiredService<IDocumentStore>();
        await using IDocumentSession session = store.LightweightSession();
        PollCreated @event = new(msg.Id, msg.Name, msg.Question, msg.CreatedAt);
        session.Events.StartStream<Poll>(msg.Id, [@event]);
        await session.SaveChangesAsync();
        return msg.Id;
    }

    // ── Validate ──────────────────────────────────────────────────────────

    [Test]
    public async Task Validate_WhenPollExists_ReturnsNoProblems()
    {
        PollId pollId = await SeedPollAsync();
        DeletePollMessage message = new(pollId, DateTimeOffset.UtcNow);
        IDocumentStore store = _host.Services.GetRequiredService<IDocumentStore>();
        await using IDocumentSession session = store.LightweightSession();

        ProblemDetails result = await DeletePollMessageHandler.Validate(message, session, CancellationToken.None);

        result.ShouldBe(WolverineContinue.NoProblems);
    }

    [Test]
    public async Task Validate_WhenPollNotFound_Returns404()
    {
        DeletePollMessage message = new(PollId.New(), DateTimeOffset.UtcNow);
        IDocumentStore store = _host.Services.GetRequiredService<IDocumentStore>();
        await using IDocumentSession session = store.LightweightSession();

        ProblemDetails result = await DeletePollMessageHandler.Validate(message, session, CancellationToken.None);

        result.Status.ShouldBe(StatusCodes.Status404NotFound);
    }

    // ── Handle ────────────────────────────────────────────────────────────

    [Test]
    public async Task Handle_WithValidMessage_AppendsDeleteEventAndPersistsToPostgres()
    {
        PollId pollId = await SeedPollAsync();
        DeletePollMessage message = new(pollId, DateTimeOffset.UtcNow);
        IMessageBus bus = _host.Services.GetRequiredService<IMessageBus>();

        await bus.InvokeAsync(message);

        IDocumentStore store = _host.Services.GetRequiredService<IDocumentStore>();
        await using IQuerySession querySession = store.QuerySession();

        // AggregateStreamAsync<Poll> is avoided — see CreatePollMessageHandlerTests for explanation.
        IReadOnlyList<JasperFx.Events.IEvent> events = await querySession.Events.FetchStreamAsync((Guid)pollId);

        events.ShouldNotBeEmpty();
        PollDeleted? deleted = events.Select(e => e.Data).OfType<PollDeleted>().FirstOrDefault();
        deleted.ShouldNotBeNull();
        deleted.DeletedAt.ShouldBe(message.DeletedAt, TimeSpan.FromSeconds(1));
    }
}
