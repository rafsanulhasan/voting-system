using VotingSystem.Shared.Domain.Abstractions.Entities;
using VotingSystem.Shared.Domain.ValueObjects;

namespace VotingSystem.Modules.Poll.Domain;

public sealed record class Poll : PollBase
{
    private sealed record class PollAnswerState(AnswerId Id, string Answer)
        : PollAnswerBase(Id, Answer);

    private Poll() { }

    public string Question { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? StartedAt { get; private set; }
    public DateTimeOffset? EndedAt { get; private set; }
    public DateTimeOffset? DeletedAt { get; private set; }
    public bool IsDeleted { get; private set; }

    public static Poll Create(string name)
    {
        Poll poll = new()
        {
            Id = PollId.New(),
            Name = name,
        };

        return poll;
    }

    /// <summary>
    /// Applies domain events to the poll to create a new instance of the aggregate.
    /// This method is used to reconstruct the state of the poll from a series of events,
    /// such as when loading the poll from an event store.
    /// </summary>
    /// <param name="pollCreated">The <see cref="PollCreated"/> event.</param>
    public void Apply(PollCreated pollCreated)
    {
        if (pollCreated is null)
        {
            return;
        }

        (Id, Name, Question, CreatedAt) = (pollCreated.Id, pollCreated.Name, pollCreated.Question, pollCreated.CreatedAt);
        IsDeleted = false;
        DeletedAt = null;
    }

    /// <summary>
    /// Applies domain events to the poll to build a new state of the aggregate.
    /// This method is used to reconstruct the state of the poll from a series of events,
    /// such as when loading the poll from an event store.
    /// </summary>
    /// <param name="pollStarted">The <see cref="PollStarted"/> event.</param>
    public void Apply(PollStarted pollStarted)
    {
        if (pollStarted is null || pollStarted.Id != Id)
        {
            return;
        }

        StartedAt = pollStarted.StartedAt;
    }

    /// <summary>
    /// Applies domain events to the poll to build a new state of the aggregate.
    /// This method is used to reconstruct the state of the poll from a series of events,
    /// such as when loading the poll from an event store.
    /// </summary>
    /// <param name="pollEnded">The <see cref="PollEnded"/> event.</param>
    public void Apply(PollEnded pollEnded)
    {
        if (pollEnded is null || pollEnded.Id != Id)
        {
            return;
        }

        EndedAt = pollEnded.EndedAt;
    }

    /// <summary>
    /// Replaces the poll answers with the latest provided answer set.
    /// </summary>
    /// <param name="pollAnswersAdded">The <see cref="PollAnswersAdded"/> event.</param>
    public void Apply(PollAnswersAdded pollAnswersAdded)
    {
        if (pollAnswersAdded is null || pollAnswersAdded.Id != Id)
        {
            return;
        }

        List<AnswerId> existingAnswerIds = [.. Answers.Select(a => a.Id)];
        foreach (AnswerId existingAnswerId in existingAnswerIds)
        {
            RemoveAnswer<PollAnswerState>(existingAnswerId);
        }

        foreach (string answer in pollAnswersAdded.Answers.Where(a => !string.IsNullOrWhiteSpace(a)))
        {
            PollAnswerState pollAnswerState = new(new AnswerId(), answer);
            AddAnswer(pollAnswerState);
        }
    }

    /// <summary>
    /// Applies poll metadata updates.
    /// </summary>
    /// <param name="pollUpdated">The <see cref="PollUpdated"/> event.</param>
    public void Apply(PollUpdated pollUpdated)
    {
        if (pollUpdated is null || pollUpdated.Id != Id || IsDeleted)
        {
            return;
        }

        Name = pollUpdated.Name;
        Question = pollUpdated.Question;
    }

    /// <summary>
    /// Soft-deletes the poll without changing polling lifecycle end state.
    /// </summary>
    /// <param name="pollDeleted">The <see cref="PollDeleted"/> event.</param>
    public void Apply(PollDeleted pollDeleted)
    {
        if (pollDeleted is null || pollDeleted.Id != Id)
        {
            return;
        }

        IsDeleted = true;
        DeletedAt = pollDeleted.DeletedAt;
    }
}
