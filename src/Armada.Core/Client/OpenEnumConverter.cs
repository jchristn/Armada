namespace Armada.Core.Client
{
    using System;
    using System.Text.Json;
    using System.Text.Json.Serialization;

    /// <summary>
    /// Converter of one enum type for client options (see <see cref="OpenEnumConverterFactory"/>). Thread-safe.
    /// </summary>
    /// <typeparam name="TEnum">Enum type.</typeparam>
    public class OpenEnumConverter<TEnum> : JsonConverter<TEnum> where TEnum : struct, Enum
    {
        #region Public-Methods

        /// <inheritdoc />
        public override TEnum Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.String) return OpenEnumNames<TEnum>.Read(reader.GetString());
            if (reader.TokenType == JsonTokenType.Number && reader.TryGetInt32(out int number)) return (TEnum)Enum.ToObject(typeof(TEnum), number);
            throw new JsonException("A " + typeof(TEnum).Name + " value is a string.");
        }

        /// <inheritdoc />
        public override TEnum ReadAsPropertyName(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            return OpenEnumNames<TEnum>.Read(reader.GetString());
        }

        /// <inheritdoc />
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="writer"/> is null.</exception>
        public override void Write(Utf8JsonWriter writer, TEnum value, JsonSerializerOptions options)
        {
            ArgumentNullException.ThrowIfNull(writer);
            writer.WriteStringValue(OpenEnumNames<TEnum>.Write(value));
        }

        /// <inheritdoc />
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="writer"/> is null.</exception>
        public override void WriteAsPropertyName(Utf8JsonWriter writer, TEnum value, JsonSerializerOptions options)
        {
            ArgumentNullException.ThrowIfNull(writer);
            writer.WritePropertyName(OpenEnumNames<TEnum>.Write(value));
        }

        #endregion
    }
}
