using LanguageExt.Common;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

using VotingSystem.Modules.Poll.Domain;
using VotingSystem.Shared.Domain.ValueObjects;

using Wolverine;
using Wolverine.Http;

namespace VotingSystem.Modules.Poll.Presentation;

public static class UpdatePollEndpoint
{
    [WolverinePut("/polls/{id}")]
    public static async Task<IResult> UpdatePoll(
        Guid id,
        [FromForm] UpdatePollRequest request,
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
                    UpdatePollMessage message = new(
                        Id: pollId,
                        Name: request.Name,
                        Question: request.Question,
                        UpdatedAt: timeProvider.GetUtcNow());
                    await messageBus.SendAsync(message);
                    return Results.Accepted($"/polls/{id}", message);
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
