using LanguageExt;
using LanguageExt.Common;

namespace VotingSystem.Shared.Domain.ValueObjects;

public readonly record struct PollId
{
    private readonly Guid _id;

    public PollId() => _id = Guid.CreateVersion7();

    private PollId(Guid id) => _id = id;

    public static readonly PollId Empty = new(Guid.Empty);

    public static OptionalResult<PollId> New(Guid id) => TryParse(id);
    public static PollId New() => new();

    public static implicit operator Guid(PollId pollId) => pollId._id;

    public static OptionalResult<PollId> TryParse(Guid? idGuid)
    {
        Guid emptyGuid = Guid.Empty;
        return idGuid switch
        {
            null => new OptionalResult<PollId>(
                new ArgumentNullException(
                    paramName: nameof(idGuid),
                    message: $"{nameof(PollId)} can't be null.")),
            { Version: not 7 } => new OptionalResult<PollId>(
                new ArgumentOutOfRangeException(
                    paramName: nameof(idGuid),
                    message: $"{nameof(PollId)} must be a valid Guid V7")),
            not null when idGuid == Guid.Empty => new OptionalResult<PollId>(Option<PollId>.None),
            _ => new(new PollId(idGuid.Value))
        };
    }

    public static OptionalResult<PollId> TryParse(string? id)
        => !Guid.TryParse(id, out Guid idGuid)
         ? new OptionalResult<PollId>(new ArgumentException(
                message: $"The provided id is not a valid {nameof(PollId)}",
                paramName: nameof(id)))
         : TryParse(idGuid);
}
