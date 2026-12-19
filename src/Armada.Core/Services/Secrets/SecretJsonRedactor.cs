namespace Armada.Core.Services.Secrets
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Text.Json.Nodes;

    /// <summary>
    /// Takes delivered values out of a JSON document (AG-8.7). It reads each text as the receiver will, so an unusual way of
    /// escaping a character does not hide a value, and the document stays valid. Pure apart from the registered values.
    /// </summary>
    public static class SecretJsonRedactor
    {
        /// <summary>
        /// Redact a document. Text that is no JSON is redacted as plain text.
        /// </summary>
        /// <param name="json">The document.</param>
        /// <returns>The document without delivered values.</returns>
        /// <exception cref="ArgumentNullException">Thrown when json is null.</exception>
        public static string Redact(string json)
        {
            ArgumentNullException.ThrowIfNull(json);
            if (json.Length == 0 || DeliveredSecrets.Current.IsEmpty) return json;
            try
            {
                return Clean(JsonNode.Parse(json))?.ToJsonString() ?? "null";
            }
            catch (Exception ex) when (ex is JsonException || ex is ArgumentException || ex is InvalidOperationException)
            {
                return DeliveredSecrets.Redact(json);
            }
        }

        private static JsonNode? Clean(JsonNode? node)
        {
            switch (node)
            {
                case JsonObject item:
                    JsonObject copy = new JsonObject();
                    foreach (KeyValuePair<string, JsonNode?> property in item.ToList())
                    {
                        item.Remove(property.Key);
                        copy[DeliveredSecrets.Redact(property.Key)] = Clean(property.Value);
                    }

                    return copy;
                case JsonArray list:
                    JsonArray kept = new JsonArray();
                    foreach (JsonNode? entry in list.ToList())
                    {
                        list.Remove(entry);
                        kept.Add(Clean(entry));
                    }

                    return kept;
                case JsonValue value:
                    string text = value.TryGetValue(out string? held) ? held : value.ToJsonString();
                    string clean = DeliveredSecrets.Redact(text, out bool redacted);
                    return redacted ? JsonValue.Create(clean) : value;
                default:
                    return null;
            }
        }
    }
}
