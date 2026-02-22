using VotingSystem.Modules.Poll.Domain;

namespace VotingSystem.Modules.Poll.Infrastructure;

public static class PollCrudInlineProjection
{
    public static PollCrudReadModel Create(PollCreated @event)
    {
        return new PollCrudReadModel
        {
            Id = (Guid)@event.Id,
            Name = @event.Name,
            Question = @event.Question,
            CreatedAt = @event.CreatedAt,
            IsDeleted = false
        };
    }

    public static PollCrudReadModel Apply(PollUpdated @event, PollCrudReadModel current)
    {
        return current with
        {
            Name = @event.Name,
            Question = @event.Question,
            UpdatedAt = @event.UpdatedAt
        };
    }

    public static PollCrudReadModel Apply(PollDeleted @event, PollCrudReadModel current)
    {
        return current with
        {
            IsDeleted = true,
            DeletedAt = @event.DeletedAt
        };
    }
}
