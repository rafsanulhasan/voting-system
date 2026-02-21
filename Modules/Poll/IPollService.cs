using VotingSystem.Modules.Poll.Domain;
using VotingSystem.Shared.Domain.ValueObjects;

namespace VotingSystem.Modules.Poll;

public interface IPollService
{
    IAsyncEnumerable<string> GetAllPolls(CancellationToken ct);
    IAsyncEnumerable<PollAnswer> GetPollAnswers(PollId pollId, CancellationToken ct);
}
