using System.Text.Json;
using System.Text.Json.Serialization;

namespace Marvel.Session;

/// <summary>Reads only the exact stored spelling of a ledger value and writes only declared members.</summary>
internal sealed class StoredSpellingJsonConverter<T> : JsonConverter<T>
    where T : struct, Enum
{
    /// <inheritdoc />
    public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String
            || !StoredSpelling<T>.TryRead(reader.GetString()!, out T value))
        {
            throw new JsonException($"{typeof(T).Name} is not a stored spelling");
        }

        return value;
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options) =>
        writer.WriteStringValue(StoredSpelling<T>.Of(value));
}
