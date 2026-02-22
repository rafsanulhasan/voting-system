namespace VotingSystem.Modules.Poll.Presentation;


public sealed record class GetPollRequest(Guid PollId);
public sealed record class UpdatePollRequest(string Name, string Question);
public sealed record class PollSummaryResponse(Guid Id, string Name);
