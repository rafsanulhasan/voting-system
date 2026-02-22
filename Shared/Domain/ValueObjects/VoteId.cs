using System.Text.Json;
using System.Text.Json.Serialization;

using LanguageExt;
using LanguageExt.Common;

namespace VotingSystem.Shared.Domain.ValueObjects;

/// <summary>
/// Serializes <see cref="VoteId"/> as a plain JSON string (UUID format).
/// Required so that System.Text.Json (used by Marten) can round-trip the value
/// without invoking the default constructor (which would generate a fresh GUIDv7).
/// </summary>
internal sealed class VoteIdJsonConverter : JsonConverter<VoteId>
{
    public override VoteId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        string? value = reader.GetString();
        return Guid.TryParse(value, out Guid id) ? (VoteId)id : VoteId.Empty;
    }

    public override void Write(Utf8JsonWriter writer, VoteId value, JsonSerializerOptions options)
        => writer.WriteStringValue(((Guid)value).ToString());
}

[JsonConverter(typeof(VoteIdJsonConverter))]
public readonly record struct VoteId
{
    private readonly Guid _id;

    public VoteId() => _id = Guid.CreateVersion7();

    private VoteId(Guid id) => _id = id;

    public static readonly VoteId Empty = new(Guid.Empty);

    /// <summary>
    /// Exposes the inner <see cref="Guid"/> value.
    /// Required by Marten's <c>ValueTypeIdGeneration.IsCandidate</c> to recognise
    /// <see cref="VoteId"/> as a strong-typed Guid wrapper for event-stream identity.
    /// </summary>
    public Guid Value => _id;

    public static implicit operator Guid(VoteId voteId) => voteId._id;

    /// <summary>
    /// Implicit conversion from <see cref="Guid"/> to <see cref="VoteId"/>.
    /// Enables Marten identity-wiring, stream-key deserialisation, and general
    /// reconstruction from a raw Guid without an explicit cast.
    /// Bypasses GUIDv7 version validation intentionally.
    /// </summary>
    public static implicit operator VoteId(Guid id) => new(id);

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
