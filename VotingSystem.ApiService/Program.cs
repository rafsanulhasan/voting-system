using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;

using StackExchange.Redis;

using VotingSystem.ApiService.Infrastructure.Database;
using VotingSystem.ApiService.Polls;

using Wolverine;
using Wolverine.RabbitMQ;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddProblemDetails();

string dbConnectionString = builder.Configuration.GetConnectionString("VotingSystemDb")
                         ?? throw new InvalidOperationException("Connection string 'VotingSystemDb' not found.");

string rabbitConnectionString = builder.Configuration.GetConnectionString("RabbitMQ")
                             ?? throw new InvalidOperationException("Connection string 'RabbitMQ' not found.");

builder.Services.AddDbContext<PollDbContext>(options =>
    options.UseNpgsql(dbConnectionString, options =>
    {
        options.MigrationsAssembly(typeof(PollDbContext).Assembly.FullName);
    }));


IConnectionMultiplexer connectionMultiplexer = await ConnectionMultiplexer.ConnectAsync(builder.Configuration.GetConnectionString("Redis")!);

builder.Services.AddStackExchangeRedisCache(opts =>
{
    opts.ConnectionMultiplexerFactory = () => Task.FromResult(connectionMultiplexer);
    opts.InstanceName = "VotingSystemApiService:";
});
builder.Services.AddHybridCache(options =>
{
    options.DefaultEntryOptions = new HybridCacheEntryOptions { Expiration = TimeSpan.FromMinutes(10) };
});

builder.Services.AddWolverine(opts =>
{
    string queueName = "voting-system";
    opts.UseRabbitMq(rabbitConnectionString);
    opts
        .ListenToRabbitQueue(queueName)
        .UseDurableInbox();
    opts
        .PublishMessage<UserVotedEvent>()
        .ToRabbitQueue(queueName)
        .UseDurableOutbox();
});

builder.Services.AddScoped<IPollService, PollService>();
builder.Services.Decorate<IPollService, CachedPollService>();

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

WebApplication app = builder.Build();

// Configure the HTTP request pipeline.
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapGet("/polls", async (IMessageBus bus, CancellationToken ct) =>
{
    return await bus.InvokeAsync<IAsyncEnumerable<Poll>>(new GetAllPollsRequest(), ct);
});

app.MapGet("/polls/{id}", async (Guid id, IMessageBus bus, CancellationToken ct) =>
{
    return await bus.InvokeAsync<IAsyncEnumerable<PollAnswer>>(new GetPollAnswersRequest(id), ct);
});

app.MapPost("/polls/vote/{id}", async (Guid id, [FromBody] PollAnswer pollAnswer, [FromHeader] string userId, IMessageBus bus, CancellationToken ct) =>
{
    await bus.InvokeAsync<bool>(new VoteOnPollRequestCommand(id, userId, pollAnswer), ct);
});

await app.RunAsync();

record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
{
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
}
