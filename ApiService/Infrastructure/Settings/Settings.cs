using System.ComponentModel.DataAnnotations;

namespace VotingSystem.ApiService.Infrastructure.Settings;

internal sealed record class AppSettings(
    [Required]
    DatabaseSettings DatabaseSettings,
    [Required]
    MessageBrokerSettings MessagingSettings,
    [Required]
    EventStoreSettings EventStoreSettings,
    [Required]
    CacheSettings CacheSettings
);

internal sealed record class DatabaseSettings(
    [Required]
    string ConnectionString,
    [Required]
    string SchemaName
);

internal sealed record class MessageBrokerSettings(
    string ConnectionString,
    string QueueName,
    string ExchangeName,
    string SchemaName
);

internal sealed record class EventStoreSettings(
    string ConnectionString,
    string SchemaName
);

internal sealed record class CacheSettings(
    [Required]
    string ConnectionString,
    [Required]
    string CacheInstanceName
);


