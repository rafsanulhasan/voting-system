using VotingSystem.Shared.Domain.ValueObjects;

namespace VotingSystem.Modules.Poll.Domain;

public interface IEvent { }

public interface IDomainEvent : IEvent { }

public interface IIntegrationEvent : IEvent { }

public sealed record class PollCreated(
    PollId Id,
    string Name,
    string Question,
    DateTimeOffset CreatedAt) : IDomainEvent, IIntegrationEvent;
public sealed record class PollStarted(PollId Id, DateTimeOffset StartedAt) : IDomainEvent;
public sealed record class PollEnded(PollId Id, DateTimeOffset EndedAt) : IDomainEvent;
public sealed record class PollAnswersAdded(PollId Id, string[] Answers) : IDomainEvent;
public sealed record class UserVoted(string UserId, PollAnswer PollAnswer) : IDomainEvent;
public sealed record class PollUpdated(
    PollId Id,
    string Name,
    string Question,
    DateTimeOffset UpdatedAt) : IDomainEvent, IIntegrationEvent;
public sealed record class PollDeleted(
    PollId Id,
    DateTimeOffset DeletedAt) : IDomainEvent, IIntegrationEvent;
