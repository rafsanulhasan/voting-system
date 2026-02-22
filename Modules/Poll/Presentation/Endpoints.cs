using JasperFx.Core;

using LanguageExt.Common;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

using VotingSystem.Modules.Poll.Domain;

using Wolverine;
using Wolverine.Http;

namespace VotingSystem.Modules.Poll.Presentation;

public static class Endpoints
{
    [WolverineGet("/polls")]
    public static async IAsyncEnumerable<PollSummaryResponse> GetAllPolls(
        [FromServices] IMessageBus messageBus,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct)
    {
        IAsyncEnumerable<Domain.Poll> stream = await messageBus.InvokeAsync<IAsyncEnumerable<Domain.Poll>>(new GetAllPollsRequest(), ct, 60.Seconds());
        await foreach (Domain.Poll poll in stream.WithCancellation(ct))
        {
            yield return new PollSummaryResponse((Guid)poll.Id, poll.Name);
        }
    }

    [WolverineGet("/polls/{id}")]
    public static async Task<IResult> GetPoll(
        Guid id,
        [FromServices] IMessageBus messageBus,
        CancellationToken ct)
    {
        OptionalResult<Domain.Poll> poll = await messageBus.InvokeAsync<OptionalResult<Domain.Poll>>(new GetPollRequest(id), ct, 60.Seconds());
        return poll.Match(
            Some: poll => Results.Ok(poll),
            None: () => Results.NotFound(),
            Fail: ex => Results.Problem(ex.Message));
    }
}
