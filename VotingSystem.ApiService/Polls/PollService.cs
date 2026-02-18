using LanguageExt;
using LanguageExt.Common;

using Microsoft.EntityFrameworkCore;

using VotingSystem.ApiService.Infrastructure.Database;

namespace VotingSystem.ApiService.Polls;

public class PollService(PollDbContext pollDbContext) : IPollService
{
    public IAsyncEnumerable<string> GetAllPolls(CancellationToken ct)
    {
        // For demonstration purposes, we return a static list of poll answers.
        // In a real application, you would typically fetch this data from a database or another service.
        return pollDbContext.Set<Poll>().Select(p => p.Name).AsAsyncEnumerable();
    }

    public IAsyncEnumerable<PollAnswer> GetPollAnswers(Guid pollId, CancellationToken _)
    {
        return pollDbContext
            .Set<Poll>()
            .Where(p => p.Id == pollId)
            .SelectMany(p => p.Answers)
            .AsAsyncEnumerable();
    }

    public async ValueTask<Result<Unit>> VoteOnPoll(
        Guid pollId,
        string userId,
        PollAnswer pollAnswer,
        CancellationToken ct)
    {
        try
        {
            Poll? poll = await pollDbContext.Set<Poll>().FirstOrDefaultAsync(p => p.Id == pollId, ct);
            if (poll is null)
            {
                return new Result<Unit>(new Exception($"Poll with id {pollId} not found."));
            }

            return await poll
                .HasUserAnswered(userId)
                .Match(
                    Succ: answered =>
                    {
                        return answered
                            ? Task.FromResult(new Result<Unit>(new Exception($"User '{userId}' has already answered the poll.")))
                            : poll
                                .AnswerPoll(userId, pollAnswer)
                                .MapAsync(async _ =>
                                {
                                    pollDbContext.Update(poll);
                                    await pollDbContext.SaveChangesAsync(ct);
                                    return Unit.Default;
                                });
                    },
                    Fail: ex => Task.FromResult(new Result<Unit>(ex)));

        }
        catch (Exception ex)
        {
            return new Result<Unit>(ex);
        }
    }
}
