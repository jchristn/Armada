namespace Test.Shared.Infrastructure.OpenApi
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Text.Json;
    using System.Text.Json.Nodes;

    /// <summary>
    /// Checks REST answers against an OpenAPI document. It is stricter than JSON Schema on one point: a property the
    /// schema does not name is an error unless the schema allows additional ones, because that is how a route that
    /// declares the wrong type shows itself. It knows the keywords the Admiral's generator writes and refuses others.
    /// Thread safe.
    /// </summary>
    public sealed class OpenApiAnswerChecker
    {
        #region Public-Members

        /// <summary>
        /// The document.
        /// </summary>
        public JsonObject Document { get; }

        #endregion

        #region Private-Members

        private static readonly HashSet<string> _Keywords = new HashSet<string>(StringComparer.Ordinal)
        {
            "$ref", "type", "format", "contentEncoding", "contentMediaType", "description", "enum", "x-enum-descriptions", "properties", "required",
            "additionalProperties", "items", "anyOf"
        };

        private readonly JsonObject _Schemas;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="document">OpenAPI document JSON.</param>
        public OpenApiAnswerChecker(string document)
        {
            Document = JsonNode.Parse(document)!.AsObject();
            _Schemas = Document["components"]!["schemas"]!.AsObject();
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Check one answer.
        /// </summary>
        /// <param name="method">HTTP method.</param>
        /// <param name="template">Route template.</param>
        /// <param name="status">HTTP status.</param>
        /// <param name="mediaType">Media type of the answer, or null when it has no body.</param>
        /// <param name="body">Body text, or null when it was not read.</param>
        /// <returns>What is wrong, one line each; empty when the answer is as documented.</returns>
        public List<string> Check(string method, string template, int status, string? mediaType, string? body)
        {
            List<string> errors = new List<string>();
            string label = method.ToUpperInvariant() + " " + template + " " + status;
            JsonNode? operation = Document["paths"]?[template.Replace("{*", "{", StringComparison.Ordinal)]?[method.ToLowerInvariant()];
            if (operation == null)
            {
                errors.Add(label + ": the document has no such route");
                return errors;
            }

            JsonObject responses = operation["responses"]!.AsObject();
            JsonNode? response = responses[status.ToString(CultureInfo.InvariantCulture)] ?? (status >= 400 ? responses["default"] : null);
            if (response == null)
            {
                errors.Add(label + ": the status is not declared");
                return errors;
            }

            JsonObject? content = response["content"]?.AsObject();
            bool empty = String.IsNullOrEmpty(body);
            if (content == null)
            {
                if (!empty) errors.Add(label + ": a body was sent and none is declared");
                return errors;
            }

            if (mediaType != null && content.ContainsKey("*/*")) return errors;
            if (mediaType == null || !content.ContainsKey(mediaType))
            {
                errors.Add(label + ": sent " + (mediaType ?? "no media type") + ", declared " + String.Join(", ", content.Select(c => c.Key)));
                return errors;
            }

            if (!mediaType.EndsWith("json", StringComparison.Ordinal)) return errors;
            if (empty)
            {
                errors.Add(label + ": a JSON body is declared and none was sent");
                return errors;
            }

            foreach (string problem in CheckValue(JsonNode.Parse(body!), content[mediaType]!["schema"]!.AsObject())) errors.Add(label + " " + problem);
            if (status >= 400) CheckCode(JsonNode.Parse(body!), label, errors);
            return errors;
        }

        /// <summary>
        /// Check a value against a schema of the document.
        /// </summary>
        /// <param name="value">Value.</param>
        /// <param name="schema">Schema.</param>
        /// <returns>What is wrong, each with its path; empty when the value fits.</returns>
        public List<string> CheckValue(JsonNode? value, JsonObject schema)
        {
            List<string> errors = new List<string>();
            Check(value, schema, "$", errors);
            return errors;
        }

        #endregion

        #region Private-Methods

        /// <summary>The schema lets a client meet a code it does not know, but this server sends registered codes only.</summary>
        private void CheckCode(JsonNode? body, string label, List<string> errors)
        {
            string? code = ((body as JsonObject)?["Data"] as JsonObject)?["Code"]?.ToString();
            if (code == null || _Schemas["ErrorCode"]!["enum"]!.AsArray().Any(known => known!.ToString() == code)) return;
            errors.Add(label + ": the code " + code + " is not in ErrorCodeRegistry");
        }

        private void Check(JsonNode? value, JsonObject schema, string path, List<string> errors)
        {
            foreach (KeyValuePair<string, JsonNode?> keyword in schema)
                if (!_Keywords.Contains(keyword.Key)) errors.Add(path + ": the checker does not know the keyword " + keyword.Key);

            if (schema["$ref"] is JsonNode reference)
            {
                string name = reference.GetValue<string>().Substring("#/components/schemas/".Length);
                if (_Schemas[name] is JsonObject target) Check(value, target, path, errors);
                else errors.Add(path + ": no schema named " + name);
                return;
            }

            if (schema["anyOf"] is JsonArray options)
            {
                List<string> first = new List<string>();
                for (int i = 0; i < options.Count; i++)
                {
                    List<string> attempt = new List<string>();
                    Check(value, options[i]!.AsObject(), path, attempt);
                    if (attempt.Count == 0) return;
                    if (i == 0) first = attempt;
                }

                errors.AddRange(first);
                return;
            }

            string kind = KindOf(value);
            List<string> types = TypesOf(schema["type"]);
            if (types.Count > 0 && !types.Contains(kind) && !(kind == "integer" && types.Contains("number")))
            {
                errors.Add(path + ": expected " + String.Join(" or ", types) + ", got " + kind);
                return;
            }

            if (value is JsonValue scalar) CheckScalar(scalar, kind, schema, path, errors);
            if (value is JsonArray array && schema["items"] is JsonObject items)
                for (int i = 0; i < array.Count; i++) Check(array[i], items, path + "[" + i + "]", errors);
            if (value is JsonObject obj) CheckObject(obj, schema, path, errors);
        }

        private static void CheckScalar(JsonValue value, string kind, JsonObject schema, string path, List<string> errors)
        {
            if (kind != "string") return;
            string text = value.GetValue<string>();
            if (schema["enum"] is JsonArray allowed && !allowed.Any(a => a!.GetValue<string>() == text)) errors.Add(path + ": \"" + text + "\" is not an allowed value");
            if (schema["format"]?.GetValue<string>() == "date-time"
                && (text.IndexOf('T', StringComparison.Ordinal) != 10 || !DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTimeOffset _)))
                errors.Add(path + ": \"" + text + "\" is not a date-time");
        }

        private void CheckObject(JsonObject value, JsonObject schema, string path, List<string> errors)
        {
            JsonObject? properties = schema["properties"] as JsonObject;
            JsonNode? additional = schema["additionalProperties"];
            if (schema["required"] is JsonArray required)
                foreach (JsonNode? name in required)
                    if (!value.ContainsKey(name!.GetValue<string>())) errors.Add(path + ": missing required " + name.GetValue<string>());

            foreach (KeyValuePair<string, JsonNode?> entry in value)
            {
                if (properties?[entry.Key] is JsonObject property) Check(entry.Value, property, path + "." + entry.Key, errors);
                else if (additional is JsonObject any) Check(entry.Value, any, path + "." + entry.Key, errors);
                else if (additional == null && schema.Count > 0) errors.Add(path + ": the schema has no property " + entry.Key);
            }
        }

        private static List<string> TypesOf(JsonNode? type)
        {
            if (type is JsonArray several) return several.Select(t => t!.GetValue<string>()).ToList();
            return type != null ? new List<string> { type.GetValue<string>() } : new List<string>();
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
                case JsonValueKind.Null: return "null";
                default: return value.ToJsonString().IndexOfAny(new char[] { '.', 'e', 'E' }) < 0 ? "integer" : "number";
            }
        }

        #endregion
    }
}
