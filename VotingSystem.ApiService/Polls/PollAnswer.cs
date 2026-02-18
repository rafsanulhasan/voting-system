namespace VotingSystem.ApiService.Polls;

public sealed class PollAnswer
{
    public Guid Id { get; set; }
    public Guid PollId { get; set; }
    public Poll Poll { get; set; } = null!;
    public string Answer { get; set; } = string.Empty;
    public int VoteCount { get; set; }
}