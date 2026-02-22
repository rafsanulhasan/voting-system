using Marten;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

using VotingSystem.Modules.Poll.Domain;

using Wolverine.Http;
using Wolverine.Marten;

namespace VotingSystem.Modules.Poll.Infrastructure;

public static class CreatePollMessageHandler
{
    public static async Task<ProblemDetails> Validate(
        CreatePollMessage message,
        IDocumentSession session,
        CancellationToken ct)
    {
        // Query PollCreated events by name. QueryRawEventDataOnly<PollCreated> queries the
        // mt_events table for events whose data type is PollCreated (the event type, not the
        // aggregate). Using Poll here would always return empty — Poll is an aggregate, not
        // an event type stored in mt_events.
        bool existsByName = await session.Events
            .QueryRawEventDataOnly<PollCreated>()
            .AnyAsync(p => p.Name == message.Name, ct);

        // Check by stream ID (avoids PollId in LINQ — Marten cannot generate SQL for custom value types).
        bool existsById = await session.Events
            .FetchStreamStateAsync((Guid)message.Id, ct) is not null;

        bool exists = existsByName || existsById;
        return exists
            ? new ProblemDetails
            {
                Status = StatusCodes.Status302Found,
                Detail = $@"Poll already exists with specified name ""{message.Name}"""
            }
            : WolverineContinue.NoProblems;
    }

    public static async Task Handle(
        CreatePollMessage message,
        IDocumentSession session,
        IMartenOutbox outbox,
        CancellationToken ct)
    {
        PollCreated @event = new(
            message.Id,
            message.Name,
            message.Question,
            message.CreatedAt);
        _ = session.Events.StartStream<Domain.Poll>(message.Id, [@event]);
        await outbox.SendAsync(@event);
        PollCreatedNotification notification = new(
            Id: message.Id,
            Name: message.Name,
            Question: message.Question
        );
        await outbox.PublishAsync(notification);
        await session.SaveChangesAsync(ct);
    }
}
