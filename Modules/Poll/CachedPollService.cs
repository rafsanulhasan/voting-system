using Microsoft.Extensions.Caching.Distributed;

using System.Runtime.CompilerServices;
using System.Text.Json;

using VotingSystem.Modules.Poll.Domain;
using VotingSystem.Shared.Domain.ValueObjects;

namespace VotingSystem.Modules.Poll;

public sealed class CachedPollService(
    IPollService pollServiceDb,
    IDistributedCache distributedCache
) : IPollService
{
    public async IAsyncEnumerable<string> GetAllPolls([EnumeratorCancellation] CancellationToken ct)
    {
        string? cachedPollsjson = await distributedCache.GetStringAsync("all_polls", ct);
        if (string.IsNullOrWhiteSpace(cachedPollsjson))
        {
            await foreach (string s in AsyncEnumerable.Empty<string>())
            {
                yield return s;
            }
            yield break;
        }

        List<Domain.Poll>? polls = JsonSerializer.Deserialize<List<Domain.Poll>>(cachedPollsjson);

        if (polls is null)
        {
            await foreach (string s in AsyncEnumerable.Empty<string>().WithCancellation(ct))
            {
                yield return s;
            }
            yield break;
        }

        if (polls.Count > 0)
        {
            foreach (string s in polls.Select(p => p.Name))
            {
                yield return s;
            }
            yield break;
        }


        await foreach (string pollName in pollServiceDb.GetAllPolls(ct).WithCancellation(ct))
        {
            yield return pollName;
        }
    }

    public async IAsyncEnumerable<PollAnswer> GetPollAnswers(
        PollId pollId,
        [EnumeratorCancellation] CancellationToken ct)
    {
        string? cachedPollsjson = await distributedCache.GetStringAsync($"poll_{pollId}", ct);
        if (string.IsNullOrWhiteSpace(cachedPollsjson))
        {
            await foreach (PollAnswer s in AsyncEnumerable.Empty<PollAnswer>().WithCancellation(ct))
            {
                yield return s;
            }
            yield break;
        }

        List<PollAnswer>? polls = JsonSerializer.Deserialize<List<PollAnswer>>(cachedPollsjson);

        if (polls is null)
        {
            await foreach (PollAnswer s in AsyncEnumerable.Empty<PollAnswer>())
            {
                yield return s;
            }
            yield break;
        }

        if (polls.Count > 0)
        {
            foreach (PollAnswer s in polls)
            {
                yield return s;
            }
            yield break;
        }

        await foreach (PollAnswer s in pollServiceDb.GetPollAnswers(pollId, ct))
        {
            yield return s;
        }
    }
}
