namespace Armada.Runtimes.Logins
{
    using System;
    using System.Globalization;
    using System.Text.Json;
    using System.Text.Json.Serialization;

    /// <summary>
    /// Reads a timestamp a CLI may print as an ISO 8601 string, Unix seconds or Unix milliseconds (null and anything else
    /// read as null), and writes ISO 8601. Thread safe.
    /// </summary>
    public sealed class FlexibleUtcJsonConverter : JsonConverter<DateTime?>
    {
        #region Public-Methods

        /// <inheritdoc />
        public override DateTime? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            switch (reader.TokenType)
            {
                case JsonTokenType.String:
                    string? text = reader.GetString();
                    if (DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out DateTime parsed))
                        return DateTime.SpecifyKind(parsed, DateTimeKind.Utc);
                    if (Int64.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out long fromText)) return FromUnix(fromText);
                    return null;
                case JsonTokenType.Number:
                    if (reader.TryGetInt64(out long number)) return FromUnix(number);
                    if (reader.TryGetDouble(out double fractional)) return FromUnix((long)fractional);
                    return null;
                case JsonTokenType.StartObject:
                case JsonTokenType.StartArray:
                    reader.Skip();
                    return null;
                default:
                    return null;
            }
        }

        /// <inheritdoc />
        public override void Write(Utf8JsonWriter writer, DateTime? value, JsonSerializerOptions options)
        {
            if (writer == null) throw new ArgumentNullException(nameof(writer));
            if (value == null) writer.WriteNullValue();
            else writer.WriteStringValue(value.Value.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture));
        }

        #endregion

        #region Private-Methods

        private static DateTime? FromUnix(long value)
        {
            if (value <= 0) return null;
            try
            {
                // Values past the year 2286 in seconds are milliseconds.
                return value > 9999999999L
                    ? DateTimeOffset.FromUnixTimeMilliseconds(value).UtcDateTime
                    : DateTimeOffset.FromUnixTimeSeconds(value).UtcDateTime;
            }
            catch (ArgumentOutOfRangeException)
            {
                return null;
            }
        }

        #endregion
    }
}
