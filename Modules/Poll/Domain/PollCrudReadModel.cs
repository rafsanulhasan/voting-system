using VotingSystem.Shared.Domain.ValueObjects;

namespace VotingSystem.Modules.Poll.Domain;

public sealed record class PollCrudReadModel
{
    public PollId Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Question { get; init; } = string.Empty;
    public IReadOnlyList<PollAnswer> Answers { get; init; } = Array.Empty<PollAnswer>();
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? UpdatedAt { get; init; }
    public DateTimeOffset? DeletedAt { get; init; }
    public bool IsDeleted { get; init; }
}
