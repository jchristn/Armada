namespace Armada.Core.Database
{
    using System;
    using System.Text.Json;
    using System.Text.Json.Serialization;

    /// <summary>
    /// Reads an enum whose value 2.0 renamed, by its present names and by the one 1.x wrote, and writes the present
    /// name. Stateless and thread safe.
    /// </summary>
    /// <typeparam name="T">Enum type.</typeparam>
    internal sealed class RenamedEnumConverter<T> : JsonConverter<T> where T : struct, Enum
    {
        /// <inheritdoc />
        public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Number) return (T)Enum.ToObject(typeof(T), reader.GetInt32());
            return Parse(reader.TokenType == JsonTokenType.String ? reader.GetString() : null);
        }

        /// <inheritdoc />
        public override T ReadAsPropertyName(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            return Parse(reader.GetString());
        }

        /// <inheritdoc />
        public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options)
        {
            writer.WriteStringValue(value.ToString());
        }

        /// <inheritdoc />
        public override void WriteAsPropertyName(Utf8JsonWriter writer, T value, JsonSerializerOptions options)
        {
            writer.WritePropertyName(value.ToString());
        }

        private T Parse(string? text)
        {
            return StoredNames.TryParse(text, out T value) ? value : throw new JsonException("'" + text + "' is not a " + typeof(T).Name + " value.");
        }
    }
}
