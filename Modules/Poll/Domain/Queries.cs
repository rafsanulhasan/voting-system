namespace VotingSystem.Modules.Poll.Domain;

public interface IQuery;

public sealed record class GetAllPollsRequest() : IQuery;
public sealed record class GetAllPollsQuery() : IQuery;
public sealed record class GetPoll(Guid PollId) : IQuery;
public sealed record class GetPollByname(string Name) : IQuery;
