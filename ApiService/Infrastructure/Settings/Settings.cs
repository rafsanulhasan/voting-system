using System.ComponentModel.DataAnnotations;

namespace VotingSystem.ApiService.Infrastructure.Settings;

internal sealed record class AppSettings
{
    [Required]
    public DatabaseSettings DatabaseSettings { get; init; } = new();

    [Required]
    public MessageBrokerSettings MessagingSettings { get; init; } = new();

    [Required]
    public EventStoreSettings EventStoreSettings { get; init; } = new();

    [Required]
    public CacheSettings CacheSettings { get; init; } = new();
}

internal sealed record class DatabaseSettings
{
    [Required]
    public string ConnectionString { get; init; } = string.Empty;

    [Required]
    public string SchemaName { get; init; } = string.Empty;
}

internal sealed record class MessageBrokerSettings
{
    public string ConnectionString { get; init; } = string.Empty;
    public string QueueName { get; init; } = string.Empty;
    public string ExchangeName { get; init; } = string.Empty;
    public string SchemaName { get; init; } = string.Empty;
}

internal sealed record class EventStoreSettings
{
    public string ConnectionString { get; init; } = string.Empty;
    public string SchemaName { get; init; } = string.Empty;
}

internal sealed record class CacheSettings
{
    [Required]
    public string ConnectionString { get; init; } = string.Empty;

    [Required]
    public string CacheInstanceName { get; init; } = string.Empty;
}

