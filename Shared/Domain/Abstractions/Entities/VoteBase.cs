using VotingSystem.Shared.Domain.ValueObjects;

namespace VotingSystem.Shared.Domain.Abstractions.Entities;

public abstract record class VoteBase(
    VoteId Id,
    string PollName
) : IEntity, IAggregate;

