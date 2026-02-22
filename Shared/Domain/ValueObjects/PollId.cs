using System.Text.Json;
using System.Text.Json.Serialization;

using LanguageExt;
using LanguageExt.Common;

namespace VotingSystem.Shared.Domain.ValueObjects;

/// <summary>
/// Serializes <see cref="PollId"/> as a plain JSON string (UUID format).
/// Required so that System.Text.Json (used by Marten) can round-trip the value
/// without invoking the default constructor (which would generate a fresh GUIDv7).
/// </summary>
internal sealed class PollIdJsonConverter : JsonConverter<PollId>
{
    public override PollId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        string? value = reader.GetString();
        return Guid.TryParse(value, out Guid id) ? (PollId)id : PollId.Empty;
    }

    public override void Write(Utf8JsonWriter writer, PollId value, JsonSerializerOptions options)
        => writer.WriteStringValue(((Guid)value).ToString());
}

[JsonConverter(typeof(PollIdJsonConverter))]
public readonly record struct PollId
{
    private readonly Guid _id;

    public PollId() => _id = Guid.CreateVersion7();

    private PollId(Guid id) => _id = id;

    public static readonly PollId Empty = new(Guid.Empty);

    /// <summary>
    /// Exposes the inner <see cref="Guid"/> value.
    /// Required by Marten's <c>ValueTypeIdGeneration.IsCandidate</c> to recognise
    /// <see cref="PollId"/> as a strong-typed Guid wrapper for event-stream identity.
    /// </summary>
    public Guid Value => _id;

    public static PollId New() => new();

    public static implicit operator Guid(PollId pollId) => pollId._id;

    /// <summary>
    /// Implicit conversion from <see cref="Guid"/> to <see cref="PollId"/>.
    /// Enables Marten identity-wiring, stream-key deserialisation, and general
    /// reconstruction from a raw Guid without an explicit cast.
    /// Bypasses GUIDv7 version validation intentionally.
    /// </summary>
    public static implicit operator PollId(Guid id) => new(id);

    public static OptionalResult<PollId> TryParse(Guid? idGuid)
    {
        return idGuid switch
        {
            null => new OptionalResult<PollId>(
                new ArgumentNullException(
                    paramName: nameof(idGuid),
                    message: $"{nameof(PollId)} can't be null.")),
            not null when idGuid == Guid.Empty => new OptionalResult<PollId>(Option<PollId>.None),
            { Version: not 7 } => new OptionalResult<PollId>(
                new ArgumentOutOfRangeException(
                    paramName: nameof(idGuid),
                    message: $"{nameof(PollId)} must be a valid Guid V7")),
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
