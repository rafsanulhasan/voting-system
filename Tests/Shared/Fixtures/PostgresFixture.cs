using Testcontainers.PostgreSql;

namespace VotingSystem.Tests.Shared.Fixtures;

/// <summary>
/// Shared Testcontainers fixture for PostgreSQL.
/// Use [OneTimeSetUp] / [OneTimeTearDown] in integration test fixtures to manage the container lifetime.
/// </summary>
internal sealed class PostgresFixture : IAsyncDisposable
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:17-alpine")
        .WithDatabase("voting_test")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();

    public string ConnectionString => _container.GetConnectionString();

    public async Task InitializeAsync() => await _container.StartAsync();

    public async ValueTask DisposeAsync() => await _container.DisposeAsync();
}
