using Marten;

using System.Runtime.CompilerServices;

using VotingSystem.Modules.Poll.Domain;

using Wolverine.Runtime;

namespace VotingSystem.Modules.Poll.Infrastructure;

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

    public static async IAsyncEnumerable<Domain.Poll> HandleAsync(
        GetAllPollsQuery _,
        IQuerySession querySession,
        [EnumeratorCancellation] CancellationToken ct)
    {
        IReadOnlyList<Domain.Poll> polls = await querySession
            .Query<Domain.Poll>()
            .ToListAsync(ct);

        foreach (Domain.Poll poll in polls)
        {
            yield return poll;
        }
    }
}
