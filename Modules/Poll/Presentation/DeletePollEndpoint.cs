using LanguageExt.Common;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

using VotingSystem.Modules.Poll.Domain;
using VotingSystem.Shared.Domain.ValueObjects;

using Wolverine;
using Wolverine.Http;

namespace VotingSystem.Modules.Poll.Presentation;

public static class DeletePollEndpoint
{
    [WolverineDelete("/polls/{id}")]
    public static async Task<IResult> DeletePoll(
        Guid id,
        [FromServices] IMessageBus messageBus,
        [FromServices] TimeProvider timeProvider,
        CancellationToken ct)
    {
        try
        {
            OptionalResult<PollId> pollIdResult = PollId.TryParse(id);
            return await pollIdResult.Match<Task<IResult>>(
                Some: async pollId =>
                {
                    DeletePollMessage message = new(
                        Id: pollId,
                        DeletedAt: timeProvider.GetUtcNow());
                    await messageBus.SendAsync(message);
                    return Results.Accepted($"/polls/{id}");
                },
                None: () => Task.FromResult<IResult>(Results.BadRequest("Poll id is empty.")),
                Fail: ex => Task.FromResult<IResult>(Results.Problem(ex.Message)));
        }
        catch (Exception ex)
        {
            return Results.Problem(ex.Message);
        }
    }
}
