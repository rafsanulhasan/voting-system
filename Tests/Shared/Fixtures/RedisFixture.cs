using Testcontainers.Redis;

namespace VotingSystem.Tests.Shared.Fixtures;

/// <summary>
/// Shared Testcontainers fixture for Redis.
/// Use [OneTimeSetUp] / [OneTimeTearDown] in integration test fixtures to manage the container lifetime.
/// </summary>
internal sealed class RedisFixture : IAsyncDisposable
{
    private readonly RedisContainer _container = new RedisBuilder("redis:7-alpine")
        .Build();

    public string ConnectionString => _container.GetConnectionString();

    public async Task InitializeAsync() => await _container.StartAsync();

    public async ValueTask DisposeAsync() => await _container.DisposeAsync();
}
