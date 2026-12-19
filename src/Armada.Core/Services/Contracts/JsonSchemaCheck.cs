namespace Armada.Core.Services.Contracts
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Text.Json;
    using System.Text.Json.Nodes;
    using System.Text.RegularExpressions;

    /// <summary>
    /// Checks a JSON document against an employee's schema (AG-6.13). Supports the keywords of <see cref="JsonSchemaNode"/>
    /// and names the first errors by their path, so a model can correct them. Thread safe.
    /// </summary>
    public static class JsonSchemaCheck
    {
        #region Public-Members

        /// <summary>
        /// Most errors reported for one document.
        /// </summary>
        public const int MaxErrors = 20;

        /// <summary>
        /// Longest schema, in characters.
        /// </summary>
        public const int MaxSchemaLength = 65536;

        #endregion

        #region Private-Members

        private static readonly HashSet<string> _Unsupported = new HashSet<string>(StringComparer.Ordinal)
        {
            "$ref", "$defs", "definitions", "allOf", "anyOf", "oneOf", "not", "if", "then", "else", "patternProperties",
            "dependentSchemas", "dependentRequired", "prefixItems", "contains", "unevaluatedProperties", "unevaluatedItems"
        };

        private static readonly HashSet<string> _Types = new HashSet<string>(StringComparer.Ordinal)
        {
            "object", "array", "string", "number", "integer", "boolean", "null"
        };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Read a schema, or say why it cannot be used.
        /// </summary>
        /// <param name="schemaJson">Schema as JSON text.</param>
        /// <param name="schema">The schema, or null.</param>
        /// <returns>Null when it can be used, else the reason.</returns>
        public static string? TryRead(string? schemaJson, out JsonSchemaNode? schema)
        {
            schema = null;
            if (String.IsNullOrWhiteSpace(schemaJson)) return "The schema is empty.";
            if (schemaJson.Length > MaxSchemaLength) return "The schema is longer than " + MaxSchemaLength + " characters.";
            try
            {
                schema = JsonSerializer.Deserialize<JsonSchemaNode>(schemaJson);
            }
            catch (JsonException ex)
            {
                return "The schema is not valid JSON Schema: " + ex.Message;
            }

            if (schema == null) return "The schema must be a JSON object.";
            return Supported(schema, "$");
        }

        /// <summary>
        /// Check a document against a schema.
        /// </summary>
        /// <param name="schema">Schema.</param>
        /// <param name="documentJson">The document as JSON text.</param>
        /// <returns>The errors, empty when it matches.</returns>
        /// <exception cref="ArgumentNullException">Thrown when schema is null.</exception>
        public static List<string> Check(JsonSchemaNode schema, string? documentJson)
        {
            ArgumentNullException.ThrowIfNull(schema);
            List<string> errors = new List<string>();
            JsonNode? document;
            try
            {
                document = String.IsNullOrWhiteSpace(documentJson) ? null : JsonNode.Parse(documentJson);
            }
            catch (JsonException ex)
            {
                errors.Add("$: not valid JSON (" + ex.Message + ").");
                return errors;
            }

            Check(schema, document, "$", errors);
            if (errors.Count > MaxErrors) errors = errors.Take(MaxErrors).Append((errors.Count - MaxErrors) + " more error(s) not shown.").ToList();
            return errors;
        }

        #endregion

        #region Private-Methods

        private static string? Supported(JsonSchemaNode schema, string path)
        {
            if (schema.Other != null)
            {
                foreach (KeyValuePair<string, JsonNode?> keyword in schema.Other)
                {
                    if (_Unsupported.Contains(keyword.Key)) return path + ": the keyword " + keyword.Key + " is not supported. Use type, properties, required, additionalProperties, items, enum, minLength, maxLength, minItems, maxItems, minimum, maximum and pattern.";
                }
            }

            foreach (string type in Types(schema))
            {
                if (!_Types.Contains(type)) return path + ": unknown type \"" + type + "\".";
            }

            if (schema.Type != null && Types(schema).Count == 0) return path + ": type must be a type name or a list of them.";
            if (schema.Pattern != null)
            {
                try { _ = new Regex(schema.Pattern, RegexOptions.None, TimeSpan.FromMilliseconds(100)); }
                catch (ArgumentException) { return path + ": pattern is not a valid regular expression."; }
            }

            if (schema.Properties != null)
            {
                foreach (KeyValuePair<string, JsonSchemaNode> property in schema.Properties)
                {
                    if (property.Value == null) return path + "." + property.Key + ": must be a schema.";
                    string? inner = Supported(property.Value, path + "." + property.Key);
                    if (inner != null) return inner;
                }
            }

            return schema.Items == null ? null : Supported(schema.Items, path + "[]");
        }

        private static void Check(JsonSchemaNode schema, JsonNode? value, string path, List<string> errors)
        {
            string kind = KindOf(value);
            List<string> types = Types(schema);
            if (types.Count > 0 && !types.Contains(kind) && !(kind == "integer" && types.Contains("number")))
            {
                errors.Add(path + ": must be " + String.Join(" or ", types) + ", not " + kind + ".");
                return;
            }

            if (schema.Enum != null && !schema.Enum.Any(allowed => JsonNode.DeepEquals(allowed, value)))
                errors.Add(path + ": must be one of " + String.Join(", ", schema.Enum.Select(e => e == null ? "null" : e.ToJsonString())) + ".");

            if (value is JsonObject obj)
            {
                foreach (string required in schema.Required ?? new List<string>())
                {
                    if (!obj.ContainsKey(required)) errors.Add(path + "." + required + ": is required.");
                }

                foreach (KeyValuePair<string, JsonNode?> property in obj)
                {
                    if (schema.Properties != null && schema.Properties.TryGetValue(property.Key, out JsonSchemaNode? inner))
                        Check(inner, property.Value, path + "." + property.Key, errors);
                    else if (schema.AdditionalProperties == false)
                        errors.Add(path + "." + property.Key + ": is not allowed.");
                }
            }
            else if (value is JsonArray array)
            {
                if (schema.MinItems.HasValue && array.Count < schema.MinItems.Value) errors.Add(path + ": needs at least " + schema.MinItems.Value + " item(s).");
                if (schema.MaxItems.HasValue && array.Count > schema.MaxItems.Value) errors.Add(path + ": may have at most " + schema.MaxItems.Value + " item(s).");
                if (schema.Items != null)
                {
                    for (int i = 0; i < array.Count; i++) Check(schema.Items, array[i], path + "[" + i + "]", errors);
                }
            }
            else if (kind == "string")
            {
                string text = value!.GetValue<string>();
                if (schema.MinLength.HasValue && text.Length < schema.MinLength.Value) errors.Add(path + ": must be at least " + schema.MinLength.Value + " character(s).");
                if (schema.MaxLength.HasValue && text.Length > schema.MaxLength.Value) errors.Add(path + ": must be at most " + schema.MaxLength.Value + " character(s).");
                if (schema.Pattern != null && !Matches(schema.Pattern, text)) errors.Add(path + ": must match the pattern " + schema.Pattern + ".");
            }
            else if (kind == "number" || kind == "integer")
            {
                decimal number = Number(value!);
                if (schema.Minimum.HasValue && number < schema.Minimum.Value) errors.Add(path + ": must be at least " + schema.Minimum.Value.ToString(CultureInfo.InvariantCulture) + ".");
                if (schema.Maximum.HasValue && number > schema.Maximum.Value) errors.Add(path + ": must be at most " + schema.Maximum.Value.ToString(CultureInfo.InvariantCulture) + ".");
            }
        }

        private static List<string> Types(JsonSchemaNode schema)
        {
            List<string> types = new List<string>();
            if (schema.Type == null) return types;
            if (schema.Type is JsonArray list)
            {
                foreach (JsonNode? item in list)
                {
                    if (item is JsonValue v && v.GetValueKind() == JsonValueKind.String) types.Add(v.GetValue<string>());
                }
            }
            else if (schema.Type is JsonValue single && single.GetValueKind() == JsonValueKind.String)
            {
                types.Add(single.GetValue<string>());
            }

            return types;
        }

        private static string KindOf(JsonNode? value)
        {
            if (value == null) return "null";
            switch (value.GetValueKind())
            {
                case JsonValueKind.Object: return "object";
                case JsonValueKind.Array: return "array";
                case JsonValueKind.String: return "string";
                case JsonValueKind.True:
                case JsonValueKind.False: return "boolean";
                case JsonValueKind.Number: return Number(value) == Math.Truncate(Number(value)) ? "integer" : "number";
                default: return "null";
            }
        }

        private static decimal Number(JsonNode value)
        {
            return Decimal.TryParse(value.ToJsonString(), NumberStyles.Float, CultureInfo.InvariantCulture, out decimal number) ? number : 0m;
        }

        private static bool Matches(string pattern, string text)
        {
            try { return Regex.IsMatch(text, pattern, RegexOptions.None, TimeSpan.FromMilliseconds(100)); }
            catch (RegexMatchTimeoutException) { return false; }
        }

        #endregion
    }
}
