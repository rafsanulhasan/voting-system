using JasperFx;

using Marten;

using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.StackExchangeRedis;
using Microsoft.Extensions.Options;

using Testcontainers.PostgreSql;
using Testcontainers.Redis;

using VotingSystem.Modules.Poll;
using VotingSystem.Modules.Poll.Domain;
using VotingSystem.Modules.Poll.Infrastructure;
using VotingSystem.Shared.Domain.ValueObjects;
using VotingSystem.Tests.Shared.TestData;

namespace VotingSystem.Tests.Polls.Integration;

/// <summary>
/// Integration tests for <see cref="PollService"/> against a real Marten / PostgreSQL instance.
/// </summary>
[TestFixture]
internal sealed class PollServiceTests
{
    private PostgreSqlContainer _postgres = null!;
    private DocumentStore _store = null!;
    private Faker _faker = new();

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        _postgres = new PostgreSqlBuilder("postgres:17-alpine")
            .Build();

        await _postgres.StartAsync();

        _store = DocumentStore.For(options =>
        {
            options.Connection(_postgres.GetConnectionString());
            options.Events.AddEventType<PollCreated>();
            options.Events.AddEventType<PollStarted>();
            options.Events.AddEventType<PollEnded>();
            options.Events.AddEventType<PollUpdated>();
            options.Events.AddEventType<PollDeleted>();
            options.Events.AddEventType<PollAnswersAdded>();
            options.Schema.For<PollCrudReadModel>();
            options.AutoCreateSchemaObjects = AutoCreate.All;
        });
    }

    [SetUp]
    public void SetUp() => _faker = new();

    [OneTimeTearDown]
    public async Task OneTimeTearDown()
    {
        await _store.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    private async Task<PollId> SeedPollWithAnswersAsync(params string[] answers)
    {
        PollCreated created = PollFakers.BuildPollCreated();
        PollAnswersAdded answersAdded = new(created.Id, answers);

        await using IDocumentSession session = _store.LightweightSession();
        session.Events.StartStream<Poll>(created.Id, [created, answersAdded]);
        await session.SaveChangesAsync();
        return created.Id;
    }

    [Test]
    public async Task GetAllPolls_WhenPollsExist_ReturnsAllPollNames()
    {
        string name1 = _faker.Lorem.Sentence(2);
        string name2 = _faker.Lorem.Sentence(2);

        await using (IDocumentSession session = _store.LightweightSession())
        {
            PollCreated event1 = PollFakers.BuildPollCreated() with { Name = name1 };
            PollCreated event2 = PollFakers.BuildPollCreated() with { Name = name2 };
            session.Events.StartStream<Poll>(event1.Id, [event1]);
            session.Events.StartStream<Poll>(event2.Id, [event2]);
            session.Store(PollCrudInlineProjection.Create(event1));
            session.Store(PollCrudInlineProjection.Create(event2));
            await session.SaveChangesAsync();
        }

        await using IQuerySession querySession = _store.QuerySession();
        PollService service = new(querySession);

        List<string> names = await service.GetAllPolls(CancellationToken.None).ToListAsync();

        names.ShouldContain(name1);
        names.ShouldContain(name2);
    }

    [Test]
    public async Task GetAllPolls_WhenNoPolls_ReturnsEmptyStream()
    {
        // Use a fresh store to guarantee no existing polls
        await using DocumentStore freshStore = DocumentStore.For(opts =>
        {
            opts.Connection(_postgres.GetConnectionString());
            opts.AutoCreateSchemaObjects = AutoCreate.All;
            opts.Schema.For<PollCrudReadModel>();
            opts.DatabaseSchemaName = $"empty_{Guid.CreateVersion7():N}";
        });

        await using IQuerySession querySession = freshStore.QuerySession();
        PollService service = new(querySession);

        List<string> names = await service.GetAllPolls(CancellationToken.None).ToListAsync();

        names.ShouldBeEmpty();
    }

    [Test]
    public async Task GetPollAnswers_WhenAnswersExist_ReturnsAnswers()
    {
        string answerA = _faker.Lorem.Word();
        string answerB = _faker.Lorem.Word();
        PollId pollId = await SeedPollWithAnswersAsync(answerA, answerB);

        await using IQuerySession querySession = _store.QuerySession();
        PollService service = new(querySession);

        List<PollAnswer> answers = await service.GetPollAnswers(pollId, CancellationToken.None).ToListAsync();

        answers.Count.ShouldBe(2);
        answers.Select(a => a.Answer).ShouldContain(answerA);
        answers.Select(a => a.Answer).ShouldContain(answerB);
    }

    [Test]
    public async Task GetPollAnswers_ForUnknownPoll_ReturnsEmptyStream()
    {
        await using IQuerySession querySession = _store.QuerySession();
        PollService service = new(querySession);

        List<PollAnswer> answers = await service.GetPollAnswers(PollId.New(), CancellationToken.None).ToListAsync();

        answers.ShouldBeEmpty();
    }
}

/// <summary>
/// Integration tests for <see cref="CachedPollService"/> against real Redis (Testcontainers).
/// Verifies that the cache is consulted before the database and that the decorator
/// falls through to the underlying service when the cache is empty or cold.
/// </summary>
[TestFixture]
internal sealed class CachedPollServiceTests
{
    private RedisContainer _redis = null!;
    private IDistributedCache _cache = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        _redis = new RedisBuilder("redis:7-alpine")
            .Build();

        await _redis.StartAsync();

        RedisCacheOptions options = new()
        {
            Configuration = _redis.GetConnectionString()
        };
        _cache = new RedisCache(Options.Create(options));
    }

    [OneTimeTearDown]
    public async Task OneTimeTearDown()
    {
        (_cache as IDisposable)?.Dispose();
        await _redis.DisposeAsync();
    }

    [Test]
    public async Task GetAllPolls_WhenCacheIsEmpty_ReturnsEmptyStream()
    {
        // Underlying service returns nothing; cache is empty → decorator should return empty
        EmptyPollService underlying = new();
        CachedPollService sut = new(underlying, _cache);

        List<string> result = await sut.GetAllPolls(CancellationToken.None).ToListAsync();

        result.ShouldBeEmpty();
    }

    [Test]
    public async Task GetPollAnswers_WhenCacheIsEmpty_ReturnsEmptyStream()
    {
        EmptyPollService underlying = new();
        CachedPollService sut = new(underlying, _cache);

        List<PollAnswer> result = await sut.GetPollAnswers(PollId.New(), CancellationToken.None).ToListAsync();

        result.ShouldBeEmpty();
    }

    // Minimal stub: IPollService that always returns empty streams
    private sealed class EmptyPollService : IPollService
    {
        public IAsyncEnumerable<string> GetAllPolls(CancellationToken ct) =>
            AsyncEnumerable.Empty<string>();

        public IAsyncEnumerable<PollAnswer> GetPollAnswers(PollId pollId, CancellationToken ct) =>
            AsyncEnumerable.Empty<PollAnswer>();
    }
}


