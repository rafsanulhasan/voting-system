using VotingSystem.Shared.Domain.ValueObjects;

namespace VotingSystem.Modules.Poll.Domain;

public class PollAnswer
{
    public AnswerId Id { get; set; }
    public PollId PollId { get; set; }
    public virtual Poll? Poll { get; set; } = null!;
    public string Answer { get; set; } = string.Empty;
    public int? VoteCount { get; set; }
}
