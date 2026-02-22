using Marten;

using System.Runtime.CompilerServices;

using VotingSystem.Modules.Poll.Domain;
using VotingSystem.Shared.Domain.Abstractions.Entities;
using VotingSystem.Shared.Domain.ValueObjects;

namespace VotingSystem.Modules.Poll;

public sealed class PollService(IQuerySession querySession)
    : IPollService
{
    public async IAsyncEnumerable<string> GetAllPolls([EnumeratorCancellation] CancellationToken ct)
    {
        // Query the materialised read model — avoids Marten custom-type LINQ limitations.
        IReadOnlyList<PollCrudReadModel> polls = await querySession
            .Query<PollCrudReadModel>()
            .ToListAsync(ct);

        foreach (PollCrudReadModel poll in polls)
        {
            yield return poll.Name;
        }
    }

    public async IAsyncEnumerable<PollAnswer> GetPollAnswers(
        PollId pollId,
        [EnumeratorCancellation] CancellationToken ct)
    {
        // Use event-stream aggregation to avoid Marten LINQ custom-type limitation.
        Domain.Poll? poll = await querySession.Events
            .AggregateStreamAsync<Domain.Poll>((Guid)pollId, token: ct);

        if (poll is null) yield break;

        foreach (PollAnswerBase answer in poll.Answers)
        {
            yield return new PollAnswer
            {
                Id = answer.Id,
                PollId = poll.Id,
                Answer = answer.Answer,
                VoteCount = null
            };
        }
    }
}
