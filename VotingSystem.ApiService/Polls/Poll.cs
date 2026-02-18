using LanguageExt;
using LanguageExt.Common;

using System.Collections.Concurrent;

namespace VotingSystem.ApiService.Polls;

public sealed class Poll
{
    private readonly List<PollAnswer> _pollAnswers = [];
    private readonly ConcurrentDictionary<string, PollAnswer> _userAnswers = [];

    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Question { get; set; } = string.Empty;
    public IReadOnlyList<PollAnswer> Answers => _pollAnswers.AsReadOnly();

    public IReadOnlyDictionary<string, PollAnswer> UserAnswers => _userAnswers;

    public Result<Unit> AddAnswer(PollAnswer pollAnswer)
    {
        if (_pollAnswers.Any(a => a.Id == pollAnswer.Id
            || a.Answer.Equals(pollAnswer.Answer, StringComparison.OrdinalIgnoreCase)))
        {
            return new Result<Unit>(new InvalidOperationException($"Answer with ID {pollAnswer.Id} already exists in the poll."));
        }

        if (string.IsNullOrWhiteSpace(pollAnswer.Answer))
        {
            return new Result<Unit>(new ArgumentException("Answer text cannot be null or whitespace.", nameof(pollAnswer.Answer)));
        }

        _pollAnswers.Add(pollAnswer);
        return Unit.Default;
    }

    public Result<Unit> AnswerPoll(string user, PollAnswer userAnswer)
    {
        if (_userAnswers.ContainsKey(user))
        {
            return new Result<Unit>(new InvalidOperationException($"User '{user}' has already answered the poll."));
        }

        _userAnswers[user] = userAnswer;
        return Unit.Default;
    }

    public Result<bool> HasUserAnswered(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return new Result<bool>(new ArgumentNullException("userId can't be empty", nameof(userId)));
        }

        return _userAnswers.ContainsKey(userId)
            ? new Result<bool>(true)
            : new Result<bool>(false);
    }
}