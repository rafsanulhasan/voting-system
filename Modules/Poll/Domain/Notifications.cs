namespace VotingSystem.Modules.Poll.Domain;

public interface INotification { }

public sealed record class PollCreatedNotification(
    Guid Id,
    string Name,
    string Question) : INotification;

public sealed record class PollStartedNotification(Guid Id, DateTimeOffset StartedAt) : INotification;
public sealed record class PollEndedNotification(Guid Id, DateTimeOffset EndedAt) : INotification;
public sealed record class UserVotedNotification(string UserId, PollAnswer PollAnswer) : INotification;
