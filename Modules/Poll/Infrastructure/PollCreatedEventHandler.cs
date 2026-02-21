using Marten;

using VotingSystem.Modules.Poll.Domain;

using Wolverine.Marten;

namespace VotingSystem.Modules.Poll.Infrastructure;

public static class PollCreatedEventHandler
{
    public static async Task Handle(
        PollCreated @event,
        IDocumentSession session,
        IMartenOutbox outbox,
        CancellationToken ct)
    {
        _ = session.Events.StartStream<Domain.Poll>(@event.Id, [@event]);
        PollCreatedNotification notification = new(
            Id: @event.Id,
            Name: @event.Name,
            Question: @event.Question
        );
        await outbox.SendAsync(notification);
        await session.SaveChangesAsync(ct);
    }
}
