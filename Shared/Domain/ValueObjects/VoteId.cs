using LanguageExt;
using LanguageExt.Common;

namespace VotingSystem.Shared.Domain.ValueObjects;

public readonly record struct VoteId
{
    private readonly Guid _id;

    public VoteId() => _id = Guid.CreateVersion7();

    private VoteId(Guid id) => _id = id;

    public static readonly VoteId Empty = new(Guid.Empty);

    public static OptionalResult<VoteId> New(Guid id) => TryParse(id);

    public static OptionalResult<VoteId> TryParse(Guid? idGuid)
    {
        Guid emptyGuid = Guid.Empty;
        return idGuid switch
        {
            null => new OptionalResult<VoteId>(
                new ArgumentNullException(
                    paramName: nameof(idGuid),
                    message: $"{nameof(VoteId)} can't be null.")),
            { Version: not 7 } => new OptionalResult<VoteId>(
                new ArgumentOutOfRangeException(
                    paramName: nameof(idGuid),
                    message: $"{nameof(VoteId)} must be a valid Guid V7")),
            not null when idGuid == Guid.Empty => new OptionalResult<VoteId>(Option<VoteId>.None),
            _ => new(new VoteId(idGuid.Value))
        };
    }

    public static OptionalResult<VoteId> TryParse(string? id)
        => !Guid.TryParse(id, out Guid idGuid)
         ? new OptionalResult<VoteId>(new ArgumentException(
                message: $"The provided id is not a valid {nameof(VoteId)}"))
         : TryParse(idGuid);
}
