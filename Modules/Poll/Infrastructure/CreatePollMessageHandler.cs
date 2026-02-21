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
        bool exists = await session.Events
            .QueryRawEventDataOnly<Domain.Poll>()
            .Where(p => p.Name == message.Name || p.Id == message.Id)
            .AnyAsync(ct);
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
