using System.Text.Json;
using System.Text.Json.Serialization;

using LanguageExt;
using LanguageExt.Common;

namespace VotingSystem.Shared.Domain.ValueObjects;

/// <summary>
/// Serializes <see cref="AnswerId"/> as a plain JSON string (UUID format).
/// Required so that System.Text.Json (used by Marten) can round-trip the value
/// without invoking the default constructor (which would generate a fresh GUIDv7).
/// </summary>
internal sealed class AnswerIdJsonConverter : JsonConverter<AnswerId>
{
    public override AnswerId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        string? value = reader.GetString();
        return Guid.TryParse(value, out Guid id) ? (AnswerId)id : AnswerId.Empty;
    }

    public override void Write(Utf8JsonWriter writer, AnswerId value, JsonSerializerOptions options)
        => writer.WriteStringValue(((Guid)value).ToString());
}

[JsonConverter(typeof(AnswerIdJsonConverter))]
public readonly record struct AnswerId
{
    private readonly Guid _id;

    public AnswerId() => _id = Guid.CreateVersion7();

    private AnswerId(Guid id) => _id = id;

    public static readonly AnswerId Empty = new(Guid.Empty);

    /// <summary>
    /// Exposes the inner <see cref="Guid"/> value.
    /// Required by Marten's <c>ValueTypeIdGeneration.IsCandidate</c> to recognise
    /// <see cref="AnswerId"/> as a strong-typed Guid wrapper for event-stream identity.
    /// </summary>
    public Guid Value => _id;

    public static implicit operator Guid(AnswerId answerId) => answerId._id;

    /// <summary>
    /// Implicit conversion from <see cref="Guid"/> to <see cref="AnswerId"/>.
    /// Enables Marten identity-wiring, stream-key deserialisation, and general
    /// reconstruction from a raw Guid without an explicit cast.
    /// Bypasses GUIDv7 version validation intentionally.
    /// </summary>
    public static implicit operator AnswerId(Guid id) => new(id);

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
