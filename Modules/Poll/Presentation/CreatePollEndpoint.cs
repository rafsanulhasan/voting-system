using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

using VotingSystem.Modules.Poll.Domain;
using VotingSystem.Shared.Domain.ValueObjects;

using Wolverine;
using Wolverine.Http;

namespace VotingSystem.Modules.Poll.Presentation;

public static class CreatePollEndpoint
{
    [WolverinePost("/polls")]
    public static async Task<IResult> CreatePoll(
        [FromForm] CreatePoll command,
        [FromServices] IMessageBus messageBus,
        [FromServices] TimeProvider timeProvider,
        CancellationToken ct)
    {
        try
        {
            CreatePollMessage mesage = new(
                Id: PollId.New(),
                Name: command.Name,
                Question: command.Question,
                CreatedAt: timeProvider.GetUtcNow()
            );

            await messageBus.SendAsync(mesage);
            return Results.AcceptedAtRoute(
                "/polls/{id}",
                new { id = mesage.Id },
                mesage);
        }
        catch (Exception ex)
        {
            return Results.Problem(ex.Message);
        }
    }
}
