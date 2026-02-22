using Microsoft.AspNetCore.Mvc.Testing;

using Testcontainers.PostgreSql;
using Testcontainers.RabbitMq;
using Testcontainers.Redis;

using VotingSystem.Modules.Poll.Domain;
using VotingSystem.Tests.Shared.TestData;

namespace VotingSystem.Tests.Polls.Api;

/// <summary>
/// Spin up the full ASP.NET Core host against real infrastructure (Testcontainers)
/// and assert HTTP contract behaviour of the Poll endpoints.
/// </summary>
[TestFixture]
internal sealed class CreatePollEndpointTests
{
    private PostgreSqlContainer _postgres = null!;
    private RedisContainer _redis = null!;
    private RabbitMqContainer _rabbit = null!;
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;
    private Faker _faker = new();

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        // Start infrastructure containers
        _postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();
        _redis = new RedisBuilder("redis:7-alpine").Build();
        _rabbit = new RabbitMqBuilder("rabbitmq:4-management-alpine").Build();

        await Task.WhenAll(
            _postgres.StartAsync(),
            _redis.StartAsync(),
            _rabbit.StartAsync()
        );

        _factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseSetting("AppSettings:DatabaseSettings:ConnectionString", _postgres.GetConnectionString());
                builder.UseSetting("AppSettings:DatabaseSettings:SchemaName", "poll_test");
                builder.UseSetting("AppSettings:EventStoreSettings:SchemaName", "events_test");
                builder.UseSetting("AppSettings:MessagingSettings:ConnectionString", _rabbit.GetConnectionString());
                builder.UseSetting("AppSettings:MessagingSettings:SchemaName", "messaging_test");
                builder.UseSetting("AppSettings:MessagingSettings:QueueName", "voting_test");
                builder.UseSetting("AppSettings:MessagingSettings:ExchangeName", "voting_test_exchange");
                builder.UseSetting("AppSettings:CacheSettings:ConnectionString", _redis.GetConnectionString());
                builder.UseSetting("AppSettings:CacheSettings:CacheInstanceName", "poll_test");
            });

        _client = _factory.CreateClient();
    }

    [SetUp]
    public void SetUp() => _faker = new();

    [OneTimeTearDown]
    public async Task OneTimeTearDown()
    {
        _client.Dispose();
        await _factory.DisposeAsync();
        await _postgres.DisposeAsync();
        await _redis.DisposeAsync();
        await _rabbit.DisposeAsync();
    }

    [Test]
    public async Task CreatePoll_WithValidData_Returns202Accepted()
    {
        CreatePoll command = PollFakers.CreatePollFaker.Generate();
        using FormUrlEncodedContent body = new(
        [
            new KeyValuePair<string, string>("Name", command.Name),
            new KeyValuePair<string, string>("Question", command.Question),
        ]);

        HttpResponseMessage response = await _client.PostAsync(new Uri("/polls", UriKind.Relative), body);

        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
    }

    [Test]
    public async Task CreatePoll_WithEmptyName_ReturnsBadRequestOrProblemDetails()
    {
        using FormUrlEncodedContent body = new(
        [
            new KeyValuePair<string, string>("Name", string.Empty),
            new KeyValuePair<string, string>("Question", _faker.Lorem.Sentence(8)),
        ]);

        HttpResponseMessage response = await _client.PostAsync(new Uri("/polls", UriKind.Relative), body);

        // Validation failure should return 400 or a ProblemDetails shape
        ((int)response.StatusCode).ShouldBeInRange(400, 499);
    }
}

/// <summary>
/// HTTP contract tests for GET /polls and GET /polls/{id}.
/// </summary>
[TestFixture]
internal sealed class GetPollEndpointTests
{
    private PostgreSqlContainer _postgres = null!;
    private RedisContainer _redis = null!;
    private RabbitMqContainer _rabbit = null!;
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        _postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();
        _redis = new RedisBuilder("redis:7-alpine").Build();
        _rabbit = new RabbitMqBuilder("rabbitmq:4-management-alpine").Build();

        await Task.WhenAll(
            _postgres.StartAsync(),
            _redis.StartAsync(),
            _rabbit.StartAsync()
        );

        _factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseSetting("AppSettings:DatabaseSettings:ConnectionString", _postgres.GetConnectionString());
                builder.UseSetting("AppSettings:DatabaseSettings:SchemaName", "poll_get_test");
                builder.UseSetting("AppSettings:EventStoreSettings:SchemaName", "events_get_test");
                builder.UseSetting("AppSettings:MessagingSettings:ConnectionString", _rabbit.GetConnectionString());
                builder.UseSetting("AppSettings:MessagingSettings:SchemaName", "messaging_get_test");
                builder.UseSetting("AppSettings:MessagingSettings:QueueName", "voting_get_test");
                builder.UseSetting("AppSettings:MessagingSettings:ExchangeName", "voting_get_test_exchange");
                builder.UseSetting("AppSettings:CacheSettings:ConnectionString", _redis.GetConnectionString());
                builder.UseSetting("AppSettings:CacheSettings:CacheInstanceName", "poll_get_test");
            });

        _client = _factory.CreateClient();
    }

    [OneTimeTearDown]
    public async Task OneTimeTearDown()
    {
        _client.Dispose();
        await _factory.DisposeAsync();
        await _postgres.DisposeAsync();
        await _redis.DisposeAsync();
        await _rabbit.DisposeAsync();
    }

    [Test]
    public async Task GetAllPolls_WhenCalled_Returns200()
    {
        HttpResponseMessage response = await _client.GetAsync(new Uri("/polls", UriKind.Relative));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Test]
    public async Task GetPoll_WithNonExistentId_Returns404()
    {
        Guid randomId = Guid.CreateVersion7();

        HttpResponseMessage response = await _client.GetAsync(new Uri($"/polls/{randomId}", UriKind.Relative));

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task DeletePoll_WithNonExistentId_ReturnsBadRequestOrAccepted()
    {
        // Endpoint validates PollId — an empty GUID returns 400, a valid-but-missing GUID returns 202 (async)
        Guid validButMissingId = Guid.CreateVersion7();

        HttpResponseMessage response = await _client.DeleteAsync(new Uri($"/polls/{validButMissingId}", UriKind.Relative));

        // 202 because the delete is dispatched async; the handler validates asynchronously
        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
    }

    [Test]
    public async Task DeletePoll_WithEmptyGuid_Returns400()
    {
        HttpResponseMessage response = await _client.DeleteAsync(new Uri($"/polls/{Guid.Empty}", UriKind.Relative));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}

