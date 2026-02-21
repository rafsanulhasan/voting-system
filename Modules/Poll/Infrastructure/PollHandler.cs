using Marten;

using System.Runtime.CompilerServices;

using VotingSystem.Modules.Poll.Domain;

namespace VotingSystem.Modules.Poll.Infrastructure;

public static class PollHandler
{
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
