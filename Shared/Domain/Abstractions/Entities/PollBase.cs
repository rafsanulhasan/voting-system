using OneOf;

using VotingSystem.Shared.Domain.ValueObjects;

namespace VotingSystem.Shared.Domain.Abstractions.Entities;

public abstract record class PollBase : IEntity, IAggregateRoot
{
    private readonly HashSet<PollAnswerBase> _answers = [];
    protected PollBase()
        : this(default, string.Empty, string.Empty, []) { }

    protected PollBase(
        PollId id,
        string name,
        string title,
        IReadOnlyList<PollAnswerBase> answers)
    {
        Id = id;
        Name = name;
        Title = title;
        _answers = [.. answers];
    }

    public PollId Id { get; protected set; }
    public string Name { get; protected set; }
    public string Title { get; protected set; }
    public IReadOnlySet<PollAnswerBase> Answers => _answers.AsReadOnly();

    protected void AddAnswer<TAnswer>(TAnswer answer)
        where TAnswer : PollAnswerBase
    {
        if (answer is null)
        {
            return;
        }
        _answers.Add(answer);
    }

    protected void EditAnswer<TAnswer>(AnswerId id, TAnswer newAnswer)
        where TAnswer : PollAnswerBase
    {
        for (int i = 0; i < _answers.Count; i++)
        {
            PollAnswerBase answer = _answers.ElementAt(i);
            if (answer.Id != id)
            {
                continue;
            }

            RemoveAnswer<TAnswer>(id);
            _answers.Add(newAnswer);
            break;
        }
    }

    protected void RemoveAnswer<TAnswer>(OneOf<TAnswer, AnswerId> answerOrAnswerId)
        where TAnswer : PollAnswerBase
    {
        answerOrAnswerId.Switch(
            answer => _answers.Remove(answer),
            answerId => _answers.RemoveWhere(a => a.Id == answerId));
    }
}

