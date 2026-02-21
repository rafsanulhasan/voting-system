using LanguageExt;
using LanguageExt.Common;

namespace VotingSystem.Shared.Domain.ValueObjects;

public readonly record struct AnswerId
{
    private readonly Guid _id;

    public AnswerId() => _id = Guid.CreateVersion7();

    private AnswerId(Guid id) => _id = id;

    public static readonly AnswerId Empty = new(Guid.Empty);

    public static OptionalResult<AnswerId> New(Guid id) => TryParse(id);

    public static OptionalResult<AnswerId> TryParse(Guid? idGuid)
    {
        Guid emptyGuid = Guid.Empty;
        return idGuid switch
        {
            null => new OptionalResult<AnswerId>(
                new ArgumentNullException(
                    paramName: nameof(idGuid),
                    message: $"{nameof(AnswerId)} can't be null.")),
            { Version: not 7 } => new OptionalResult<AnswerId>(
                new ArgumentOutOfRangeException(
                    paramName: nameof(idGuid),
                    message: $"{nameof(AnswerId)} must be a valid Guid V7")),
            not null when idGuid == Guid.Empty => new OptionalResult<AnswerId>(Option<AnswerId>.None),
            _ => new(new AnswerId(idGuid.Value))
        };
    }

    public static OptionalResult<AnswerId> TryParse(string? id)
        => !Guid.TryParse(id, out Guid idGuid)
         ? new OptionalResult<AnswerId>(new ArgumentException(
                message: $"The provided id is not a valid {nameof(AnswerId)}"))
         : TryParse(idGuid);
}
