namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json;
    using System.Text.Json.Nodes;

    /// <summary>
    /// Finds the identifier of the record a call is about, in its answer or in its arguments.
    /// </summary>
    public static class RecordIdReader
    {
        private const int _MaxLength = 128;

        /// <summary>
        /// The identifier an answer names: its own Id, or that of the first record inside it.
        /// </summary>
        /// <param name="json">The answer, or null.</param>
        /// <returns>The identifier, or null when there is none.</returns>
        public static string? FromAnswer(string? json)
        {
            JsonObject? answer = Parse(json);
            if (answer == null) return null;
            string? own = Text(answer, name => name.Equals("id", StringComparison.OrdinalIgnoreCase));
            if (own != null) return own;
            foreach (KeyValuePair<string, JsonNode?> member in answer)
            {
                if (member.Value is not JsonObject nested) continue;
                string? inner = Text(nested, name => name.Equals("id", StringComparison.OrdinalIgnoreCase));
                if (inner != null) return inner;
            }

            return Text(answer, name => name.EndsWith("Id", StringComparison.Ordinal));
        }

        /// <summary>
        /// The identifier arguments name: id, or the first argument whose name ends in Id.
        /// </summary>
        /// <param name="json">The arguments, or null.</param>
        /// <returns>The identifier, or null when there is none.</returns>
        public static string? FromArguments(string? json)
        {
            JsonObject? arguments = Parse(json);
            if (arguments == null) return null;
            return Text(arguments, name => name.Equals("id", StringComparison.OrdinalIgnoreCase)) ?? Text(arguments, name => name.EndsWith("Id", StringComparison.Ordinal));
        }

        private static JsonObject? Parse(string? json)
        {
            if (String.IsNullOrWhiteSpace(json)) return null;
            try
            {
                return JsonNode.Parse(json) as JsonObject;
            }
            catch (JsonException)
            {
                return null;
            }
        }

        private static string? Text(JsonObject source, Func<string, bool> matches)
        {
            foreach (KeyValuePair<string, JsonNode?> member in source)
            {
                if (!matches(member.Key) || member.Value is not JsonValue value || value.GetValueKind() != JsonValueKind.String) continue;
                string text = value.GetValue<string>();
                if (text.Length > 0 && text.Length <= _MaxLength) return text;
            }

            return null;
        }
    }
}
