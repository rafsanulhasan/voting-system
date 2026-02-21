using Marten;

using System.Runtime.CompilerServices;

using VotingSystem.Modules.Poll.Domain;
using VotingSystem.Shared.Domain.Abstractions.Entities;
using VotingSystem.Shared.Domain.ValueObjects;

namespace VotingSystem.Modules.Poll;

public class PollService(IQuerySession querySession)
    : IPollService
{
    public async IAsyncEnumerable<string> GetAllPolls([EnumeratorCancellation] CancellationToken ct)
    {
        IReadOnlyList<Domain.Poll> polls = await querySession
            .Query<Domain.Poll>()
            .ToListAsync(ct);

        foreach (Domain.Poll poll in polls)
        {
            yield return poll.Name;
        }
    }

    public async IAsyncEnumerable<PollAnswer> GetPollAnswers(
        PollId pollId,
        [EnumeratorCancellation] CancellationToken ct)
    {
        IReadOnlyList<Domain.Poll> polls = await querySession
            .Query<Domain.Poll>()
            .Where(p => p.Id == pollId)
            .ToListAsync(ct);

        foreach (Domain.Poll poll in polls)
        {
            foreach (PollAnswerBase answer in poll.Answers)
            {
                PollAnswer pollAnswer = new()
                {
                    Id = answer.Id,
                    PollId = poll.Id,
                    Answer = answer.Answer,
                    VoteCount = null
                };
                yield return pollAnswer;
            }
        }
    }
}
