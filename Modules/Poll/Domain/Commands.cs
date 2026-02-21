namespace VotingSystem.Modules.Poll.Domain;

public interface ICommand { }
public sealed record class CreatePoll(string Name, string Question) : ICommand;
public sealed record class StartPoll(Guid Id) : ICommand;
public sealed record class EndPoll(Guid Id) : ICommand;
public sealed record class AddPollAnswers(Guid Id, string[] Answers) : ICommand;
public sealed record class Vote(string UserId, Guid PollId, Guid PollAnswerId) : ICommand;

