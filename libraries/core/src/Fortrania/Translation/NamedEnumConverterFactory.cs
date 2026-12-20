using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Fortrania.Translation;

/// <summary>
/// Reads and writes an enumeration by the name of its value and by nothing
/// else: a file a person writes says <c>"free"</c>, and a number there, or
/// several names where one value is meant, is a mistake to be told of and
/// not a value to be guessed at.
/// </summary>
/// <remarks>
/// The platform's converter of enumerations by name does the reading and
/// the writing; it is told to take no number, and what it would still
/// take, names with commas between for an enumeration that is no set of
/// flags, is refused here before it sees them.
/// </remarks>
internal sealed class NamedEnumConverterFactory : JsonConverterFactory
{
    private readonly JsonStringEnumConverter _byName = new(JsonNamingPolicy.CamelCase, allowIntegerValues: false);

    /// <inheritdoc/>
    public override bool CanConvert(Type typeToConvert) => typeToConvert.IsEnum;

    /// <inheritdoc/>
    public override JsonConverter? CreateConverter(Type typeToConvert, JsonSerializerOptions options)
    {
        var inner = _byName.CreateConverter(typeToConvert, options);
        return typeToConvert.GetCustomAttribute<FlagsAttribute>() is not null
            ? inner
            : (JsonConverter?)Activator.CreateInstance(typeof(OneName<>).MakeGenericType(typeToConvert), inner);
    }

    // An enumeration that is no set of flags: one name, whole.
    private sealed class OneName<T>(JsonConverter<T> inner) : JsonConverter<T>
        where T : struct, Enum
    {
        public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            reader.TokenType == JsonTokenType.String && reader.ValueSpan.Contains((byte)',')
                ? throw new JsonException($"'{reader.GetString()}' is several names, where one value of {typeToConvert.Name} is meant.")
                : inner.Read(ref reader, typeToConvert, options);

        public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options) => inner.Write(writer, value, options);
    }
}
