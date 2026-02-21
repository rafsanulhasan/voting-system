using Marten;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

using VotingSystem.Modules.Poll.Domain;

using Wolverine.Http;
using Wolverine.Marten;

namespace VotingSystem.Modules.Poll.Infrastructure;

public static class UserVotedEventHandler
{
    public static async Task<ProblemDetails> Validate(
        UserVoted @event,
        IDocumentSession session,
        CancellationToken ct)
    {
        Guid? pollId = @event.PollAnswer?.PollId;
        if (pollId is null)
            return new ProblemDetails()
            {
                Status = StatusCodes.Status400BadRequest,
                Detail = "Poll 1uestion is required for voting",
                Title = "Invalid request"
            };
        if (pollId == Guid.Empty)
            return new ProblemDetails()
            {
                Status = StatusCodes.Status412PreconditionFailed,
                Detail = "Poll 1uestion is required for voting",
                Title = "Invalid request"
            };
        bool pollExists = await session.Events
            .QueryRawEventDataOnly<Domain.Poll>()
            .Where(p => p.Id == pollId)
            .AnyAsync(ct);
        return pollExists
            ? WolverineContinue.NoProblems
            : new ProblemDetails
            {
                Title = "Poll not found",
                Detail = $"No poll with ID {pollId} was found.",
                Status = StatusCodes.Status404NotFound
            };
    }

    public static async Task Handle(
        UserVoted @event,
        IDocumentSession session,
        IMartenOutbox outbox,
        CancellationToken ct)
    {
        session.Events.Append(@event.PollAnswer.PollId, @event);
        UserVotedNotification notification = new(
            UserId: @event.UserId,
            PollAnswer: @event.PollAnswer
        );
        await outbox.SendAsync(notification);
        await session.SaveChangesAsync(ct);
    }
}
