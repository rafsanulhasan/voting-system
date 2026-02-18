using LanguageExt;
using LanguageExt.Common;

using Wolverine.Runtime;

namespace VotingSystem.ApiService.Polls;

public static class PollHandler
{
    public static IAsyncEnumerable<string> HandleAsync(
        GetAllPollsRequest _, 
        IPollService pollService, 
        CancellationToken ct)
    {
        return pollService.GetAllPolls(ct);
    }
    public static IAsyncEnumerable<PollAnswer> HandleAsync(
        GetPollAnswersRequest req,
        IPollService pollService,
        CancellationToken ct)
    {
        return pollService.GetPollAnswers(req.PollId, ct);
    }

    public static async ValueTask<bool> HandleAsync(
        VoteOnPollRequestCommand req,
        MessageContext msgContext)
    {
        await msgContext.PublishAsync(
            new UserVotedEvent(req.PollId, req.UserId, req.PollAnswer));
        return true;
    }

    public static async ValueTask<Result<Unit>> HandleAsync(
        UserVotedEvent evt,
        IPollService pollService,
        MessageContext msgContext,
        CancellationToken ct)
    {
        return await pollService.VoteOnPoll(evt.PollId, evt.UserId, evt.PollAnswer, ct);
    }
}

public sealed record class GetAllPollsRequest();
public sealed record class GetPollAnswersRequest(Guid PollId);
public sealed record class VoteOnPollRequestCommand(Guid PollId, string UserId, PollAnswer PollAnswer);
public sealed record class UserVotedEvent(Guid PollId, string UserId, PollAnswer PollAnswer);