using VotingSystem.Shared.Domain.ValueObjects;

namespace VotingSystem.Modules.Poll.Domain;

public interface IMessage;

public sealed record class CreatePollMessage(
    PollId Id,
    string Name,
    string Question,
    DateTimeOffset CreatedAt) : IMessage;

public sealed record class UpdatePollMessage(
    PollId Id,
    string Name,
    string Question,
    DateTimeOffset UpdatedAt) : IMessage;

public sealed record class DeletePollMessage(
    PollId Id,
    DateTimeOffset DeletedAt) : IMessage;
