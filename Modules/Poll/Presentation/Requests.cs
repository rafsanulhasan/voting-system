namespace VotingSystem.Modules.Poll.Presentation;


public sealed record class GetAllPollsRequest();
public sealed record class GetPollRequest(Guid PollId);
public sealed record class UpdatePollRequest(string Name, string Question);
