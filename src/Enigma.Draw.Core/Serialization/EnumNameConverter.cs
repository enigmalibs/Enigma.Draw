using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Enigma.Draw.Core.Serialization;

/// <summary>
/// Writes an enumeration value as its camelCase name, and reads exactly one such name, in any letter case.
/// </summary>
/// <remarks>
/// <see cref="JsonStringEnumConverter"/> also reads a comma-separated list and combines its values: for an
/// enumeration that is not a set of flags, the result can be a value that does not exist, which drawing and
/// saving then fail on.
/// </remarks>
internal sealed class EnumNameConverter : JsonConverterFactory
{
    /// <inheritdoc />
    public override bool CanConvert(Type typeToConvert)
    {
        ArgumentNullException.ThrowIfNull(typeToConvert);

        return typeToConvert.IsEnum;
    }

    /// <inheritdoc />
    public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options)
        => (JsonConverter)Activator.CreateInstance(typeof(Converter<>).MakeGenericType(typeToConvert))!;

    private sealed class Converter<TEnum> : JsonConverter<TEnum>
        where TEnum : struct, Enum
    {
        private readonly Dictionary<string, TEnum> _values = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<TEnum, string> _names = [];

        public Converter()
        {
            foreach (TEnum value in Enum.GetValues<TEnum>())
            {
                string name = JsonNamingPolicy.CamelCase.ConvertName(value.ToString());
                _values[name] = value;
                _names[value] = name;
            }
        }

        public override TEnum Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
            => reader.TokenType == JsonTokenType.String && _values.TryGetValue(reader.GetString()!, out TEnum value)
                ? value
                : throw new JsonException($"The value is not one of the names of {typeof(TEnum).Name}.");

        public override void Write(Utf8JsonWriter writer, TEnum value, JsonSerializerOptions options)
            => writer.WriteStringValue(
                _names.TryGetValue(value, out string? name)
                    ? name
                    : throw new JsonException($"{value} is not a value of {typeof(TEnum).Name}."));
    }
}
