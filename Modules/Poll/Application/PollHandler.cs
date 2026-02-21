using System.Runtime.CompilerServices;

using VotingSystem.Modules.Poll.Domain;
using VotingSystem.Modules.Poll.Presentation;

using Wolverine.Runtime;

namespace VotingSystem.Modules.Poll.Application;

public static class PollHandler
{
    public static async IAsyncEnumerable<Domain.Poll> HandleAsync(
        GetAllPollsRequest _,
        MessageContext context,
        [EnumeratorCancellation] CancellationToken ct)
    {
        IAsyncEnumerable<Domain.Poll> polls = await context.InvokeAsync<IAsyncEnumerable<Domain.Poll>>(new GetAllPollsQuery(), ct);
        await foreach (Domain.Poll? poll in polls.WithCancellation(ct))
        {
            yield return poll;
        }
    }

    //public static Domain.Poll HandleAsync(
    //    GetPollRequest req,
    //    IPollService pollService,
    //    CancellationToken ct)
    //{
    //    return pollService.GetAllPolls(req.PollId, ct);
    //}
}
