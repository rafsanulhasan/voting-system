using Ardalis.GuardClauses;

using Humanizer;

using JasperFx;
using JasperFx.Resources;

using Marten;

using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Caching.Memory;

using StackExchange.Redis;

using VotingSystem.ApiService.Infrastructure.Settings;
using VotingSystem.Shared.Domain.Abstractions;

using Weasel.Core;

using Wolverine;
using Wolverine.FluentValidation;
using Wolverine.Http;
using Wolverine.Marten;
using Wolverine.Persistence.Durability;
using Wolverine.Postgresql;
using Wolverine.RabbitMQ;
using Wolverine.SignalR;

using ZiggyCreatures.Caching.Fusion;
using ZiggyCreatures.Caching.Fusion.Backplane;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder
    .Configuration
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional: true, reloadOnChange: true)
    .AddEnvironmentVariables()
    .AddUserSecrets(typeof(Program).Assembly);

AppSettings appSettings = builder.Configuration.GetSection(nameof(AppSettings)).Get<AppSettings>()
                       ?? throw new InvalidOperationException("Failed to bind AppSettings from configuration.");

// Add services to the container.
builder.Services.AddProblemDetails();
Guard.Against.NullOrWhiteSpace(appSettings.DatabaseSettings?.ConnectionString);
Guard.Against.NullOrWhiteSpace(appSettings.MessagingSettings?.ConnectionString);
Guard.Against.NullOrWhiteSpace(appSettings.CacheSettings?.ConnectionString);

string dbConnectionString = appSettings.DatabaseSettings.ConnectionString;
string rabbitConnectionString = appSettings.MessagingSettings.ConnectionString;
string redisConnectionString = appSettings.CacheSettings.ConnectionString;

builder
    .Services
    .AddMarten(configure: options =>
    {
        Guard.Against.NullOrWhiteSpace(appSettings.DatabaseSettings.SchemaName);
        options.DatabaseSchemaName = appSettings.DatabaseSettings.SchemaName;
        options.AutoCreateSchemaObjects = AutoCreate.All;
        options.Connection(dbConnectionString);
        options.Advanced.DuplicatedFieldEnumStorage = EnumStorage.AsString;
        options.Advanced.DuplicatedFieldUseTimestampWithoutTimeZoneForDateTime = false;
        options.Events.DatabaseSchemaName = appSettings.EventStoreSettings.SchemaName;
        options.Events.EnableUniqueIndexOnEventId = true;
    })
    .IntegrateWithWolverine();

builder.Host.UseWolverine(options =>
{
    options.PersistMessagesWithPostgresql(
        dbConnectionString,
        appSettings.MessagingSettings.SchemaName,
        MessageStoreRole.Main);
    options.UseFluentValidation();
    string queueName = appSettings.MessagingSettings.QueueName;
    options
        .UseRabbitMq(rabbitConnectionString)
        .EnableWolverineControlQueues();
    options
        .ListenToRabbitQueue(queueName)
        .UseDurableInbox()
        .ListenWithStrictOrdering();
    options.Publish(expression =>
    {
        expression.MessagesImplementing<IIntegrationEvent>();
        expression.ToRabbitQueue(
            queueName,
            q => q.BindExchange(appSettings.MessagingSettings.ExchangeName));
    });

    options.Publish(expression =>
    {
        expression.MessagesImplementing<INotificationEvent>();
        expression.ToSignalR();
    });

    options.Policies.AutoApplyTransactions();
});
builder.Services.AddWolverineHttp();

IConnectionMultiplexer connectionMultiplexer = await ConnectionMultiplexer.ConnectAsync(redisConnectionString);

builder.Services.AddMemoryCache();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddStackExchangeRedisCache(opts =>
{
    opts.ConnectionMultiplexerFactory = () => Task.FromResult(connectionMultiplexer);
    Guard.Against.NullOrWhiteSpace(appSettings.CacheSettings.CacheInstanceName);
    opts.InstanceName = appSettings.CacheSettings.CacheInstanceName;
});

builder.Services.AddFusionCacheStackExchangeRedisBackplane(options =>
{
    options.ConnectionMultiplexerFactory = () => Task.FromResult(connectionMultiplexer);
});
builder.Services.AddFusionCacheSystemTextJsonSerializer();
builder
    .Services
    .AddFusionCache()
    .WithMemoryCache(sp => sp.GetRequiredService<IMemoryCache>())
    .WithDistributedCache(sp => sp.GetRequiredService<IDistributedCache>())
    .WithBackplane(sp => sp.GetRequiredService<IFusionCacheBackplane>())
    .WithRegisteredDistributedLocker()
    .TryWithRegisteredSerializer();

builder.Services.AddHybridCache(options =>
{
    options.DefaultEntryOptions = new HybridCacheEntryOptions
    {
        Expiration = 10.Minutes()
    };
});

builder.Host.UseResourceSetupOnStartup(StartupAction.SetupOnly);

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

WebApplication app = builder.Build();

// Configure the HTTP request pipeline.
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapWolverineEndpoints(options =>
{
    options.UseDataAnnotationsValidationProblemDetailMiddleware();
});

await app.RunJasperFxCommands(args);
