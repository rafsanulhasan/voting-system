using Marten;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

using VotingSystem.Modules.Poll.Domain;

using Wolverine;
using Wolverine.Http;
using Wolverine.Marten;

namespace VotingSystem.Modules.Poll.Infrastructure;

public static class PollEndedEventHandler
{
    public static async Task<ProblemDetails> Validate(
        PollEnded @event,
        IDocumentSession session,
        CancellationToken ct)
    {
        bool pollExists = await session.Events
            .QueryRawEventDataOnly<Domain.Poll>()
            .Where(p => p.Id == @event.Id)
            .AnyAsync(ct);
        return pollExists
            ? WolverineContinue.NoProblems
            : new ProblemDetails
            {
                Title = "Poll not found",
                Detail = $"No poll with ID {@event.Id} was found.",
                Status = StatusCodes.Status404NotFound
            };
    }

    public static async Task Handle(
        PollEnded @event,
        IDocumentSession session,
        IMartenOutbox outbox,
        CancellationToken ct)
    {
        session.Events.Append(@event.Id, @event);
        PollEndedNotification notification = new(
            Id: @event.Id,
            EndedAt: @event.EndedAt
        );
        await outbox.SendAsync(notification);
        PollEndedNotification endedNotification = new(
            Id: @event.Id,
            EndedAt: @event.EndedAt.AddMinutes(20)
        );
        await outbox.ScheduleAsync(endedNotification, endedNotification.EndedAt);
        await session.SaveChangesAsync(ct);
    }
}
