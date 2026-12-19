namespace Armada.Server.A2A
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json;
    using System.Text.Json.Serialization;

    /// <summary>
    /// Reads the details of an A2A error. Voltaic 2.7.0 writes JSON-RPC details as one plain object, such as
    /// <c>{"taskId":"..."}</c>, where A2A 1.0 asks for an array of typed objects: such an object becomes the metadata of
    /// one entry, whose reason is left empty.
    /// </summary>
    internal sealed class A2AErrorInfoListConverter : JsonConverter<List<A2AErrorInfo>>
    {
        /// <inheritdoc />
        public override List<A2AErrorInfo>? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.StartArray)
            {
                List<A2AErrorInfo> entries = new List<A2AErrorInfo>();
                while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
                    entries.Add(JsonSerializer.Deserialize<A2AErrorInfo>(ref reader, options) ?? new A2AErrorInfo());
                return entries;
            }

            A2AErrorInfo info = new A2AErrorInfo();
            if (reader.TokenType != JsonTokenType.StartObject)
            {
                info.Metadata["detail"] = Text(ref reader);
                return new List<A2AErrorInfo> { info };
            }

            while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
            {
                string name = reader.GetString() ?? String.Empty;
                reader.Read();
                info.Metadata[name] = Text(ref reader);
            }

            return new List<A2AErrorInfo> { info };
        }

        /// <inheritdoc />
        public override void Write(Utf8JsonWriter writer, List<A2AErrorInfo> value, JsonSerializerOptions options)
        {
            writer.WriteStartArray();
            foreach (A2AErrorInfo info in value) JsonSerializer.Serialize(writer, info, options);
            writer.WriteEndArray();
        }

        // Metadata values are strings: a list is joined with commas, as A2A asks of supportedVersions.
        private static string Text(ref Utf8JsonReader reader)
        {
            if (reader.TokenType == JsonTokenType.String) return reader.GetString() ?? String.Empty;
            if (reader.TokenType == JsonTokenType.StartArray) return String.Join(",", JsonSerializer.Deserialize<List<object?>>(ref reader) ?? new List<object?>());
            return JsonSerializer.Deserialize<object?>(ref reader)?.ToString() ?? String.Empty;
        }
    }
}
