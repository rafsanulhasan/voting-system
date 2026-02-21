using VotingSystem.Shared.Domain.ValueObjects;

namespace VotingSystem.Shared.Domain.Abstractions.Entities;

public abstract record class PollAnswerBase(
    AnswerId Id,
    string Answer
) : IEntity, IAggregate;

