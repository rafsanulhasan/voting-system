using Marten;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

using VotingSystem.Modules.Poll.Domain;

using Wolverine.Http;
using Wolverine.Marten;

namespace VotingSystem.Modules.Poll.Infrastructure;

public static class DeletePollMessageHandler
{
    public static async Task<ProblemDetails> Validate(
        DeletePollMessage message,
        IDocumentSession session,
        CancellationToken ct)
    {
        bool pollExists = await session.Events
            .QueryRawEventDataOnly<Domain.Poll>()
            .Where(p => p.Id == message.Id)
            .AnyAsync(ct);
        return pollExists
            ? WolverineContinue.NoProblems
            : new ProblemDetails
            {
                Title = "Poll not found",
                Detail = $"No poll with ID {message.Id} was found.",
                Status = StatusCodes.Status404NotFound
            };
    }

    public static async Task Handle(
        DeletePollMessage message,
        IDocumentSession session,
        IMartenOutbox outbox,
        CancellationToken ct)
    {
        PollDeleted @event = new(
            Id: message.Id,
            DeletedAt: message.DeletedAt);

        session.Events.Append(message.Id, @event);
        await outbox.SendAsync(@event);
        await session.SaveChangesAsync(ct);
    }
}
