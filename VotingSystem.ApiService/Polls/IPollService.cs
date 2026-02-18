
using LanguageExt;
using LanguageExt.Common;

namespace VotingSystem.ApiService.Polls;

public interface IPollService
{
    IAsyncEnumerable<string> GetAllPolls(CancellationToken ct);
    IAsyncEnumerable<PollAnswer> GetPollAnswers(Guid pollId, CancellationToken ct);

    ValueTask<Result<Unit>> VoteOnPoll(
        Guid pollId,
        string userId,
        PollAnswer pollAnswer,
        CancellationToken ct);
}