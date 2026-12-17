namespace Armada.Server.WebSocket
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;
    using System.Text.Json;
    using System.Text.Json.Nodes;

    /// <summary>
    /// The REST request a command message stands for.
    /// </summary>
    public sealed class WebSocketCommandRequest
    {
        #region Public-Members

        /// <summary>
        /// HTTP method.
        /// </summary>
        public string Method { get; }

        /// <summary>
        /// Path with its parameters filled and escaped.
        /// </summary>
        public string Path { get; }

        /// <summary>
        /// Query string without the question mark; empty when there is none.
        /// </summary>
        public string Query { get; }

        /// <summary>
        /// JSON body, or null.
        /// </summary>
        public string? Body { get; }

        #endregion

        #region Constructors-and-Factories

        private WebSocketCommandRequest(string method, string path, string query, string? body)
        {
            Method = method;
            Path = path;
            Query = query;
            Body = body;
        }

        /// <summary>
        /// Build the request of a command.
        /// </summary>
        /// <param name="command">Declared command.</param>
        /// <param name="message">Client message.</param>
        /// <returns>Request.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the message does not fill the route.</exception>
        public static WebSocketCommandRequest Build(WebSocketCommandDescriptor command, WebSocketCommand message)
        {
            if (command == null) throw new ArgumentNullException(nameof(command));
            if (message == null) throw new ArgumentNullException(nameof(message));

            JsonObject data = message.Data as JsonObject ?? new JsonObject();
            string? id = FirstFilled(message.Id, ShortcutText(command.IdField, message, data));
            string method = command.Method ?? "POST";
            string? route = command.Route;
            bool isList = command.IsList;
            HashSet<string> consumed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (command.Name == WebSocketCommandCatalog.EnumerateCommand)
            {
                route = EnumerateRoute(message.EntityType);
                isList = true;
            }

            if (String.IsNullOrEmpty(route)) throw new ArgumentException("The command " + command.Name + " has no route.");
            if (command.IdField != null && command.IdField.StartsWith(_DataPrefix, StringComparison.Ordinal)) consumed.Add(command.IdField.Substring(_DataPrefix.Length));

            foreach (WebSocketCommandRoute alternate in command.Alternates)
            {
                consumed.Add(alternate.DataField);
                if (id == null) id = TextOf(data[alternate.DataField]);
                if (id != null && id.StartsWith(alternate.IdPrefix, StringComparison.Ordinal)) route = alternate.Route;
            }

            string path = FillPath(route, id, message.Path);
            List<KeyValuePair<string, string>> query = new List<KeyValuePair<string, string>>();
            AddShortcuts(query, command.ToQuery, message);

            if (isList)
            {
                JsonObject filter = new JsonObject();
                AddShortcuts(filter, command.ToBody, message);
                CopyInto(filter, data);
                if (message.Query != null) CopyInto(filter, message.Query);
                return new WebSocketCommandRequest(method, path, QueryString(query), filter.ToJsonString());
            }

            AddQuery(query, message.Query, null);
            if (method == "GET")
            {
                if (message.Data != null && message.Data is not JsonObject) throw new ArgumentException("data must be an object.");
                AddQuery(query, data, consumed);
                return new WebSocketCommandRequest(method, path, QueryString(query), null);
            }

            string? body = message.Data?.ToJsonString();
            if (command.ToBody.Count > 0)
            {
                JsonObject merged = new JsonObject();
                AddShortcuts(merged, command.ToBody, message);
                CopyInto(merged, data);
                body = merged.ToJsonString();
            }

            if (body == null && method != "DELETE") body = "{}";
            return new WebSocketCommandRequest(method, path, QueryString(query), body);
        }

        #endregion

        #region Private-Members

        private const string _DataPrefix = "data.";

        #endregion

        #region Private-Methods

        private static string EnumerateRoute(string? entityType)
        {
            WebSocketEnumerateType? type = WebSocketSurface.FindEnumerateType(entityType);
            if (type != null) return type.Route;
            string names = String.Join(", ", WebSocketSurface.EnumerateTypes.Select(t => t.Name));
            throw new ArgumentException((String.IsNullOrWhiteSpace(entityType) ? "entityType is required" : "Unknown entity type: " + entityType) + ". Valid types: " + names);
        }

        private static string FillPath(string route, string? id, Dictionary<string, string>? named)
        {
            IReadOnlyList<string> parameters = WebSocketCommandDescriptor.ParametersOf(route);
            if (named != null)
            {
                foreach (string name in named.Keys)
                {
                    if (!parameters.Contains(name, StringComparer.OrdinalIgnoreCase)) throw new ArgumentException("path." + name + " is not a parameter of " + route + ".");
                }
            }

            StringBuilder path = new StringBuilder();
            int filled = 0;
            foreach (string segment in route.Split('/', StringSplitOptions.RemoveEmptyEntries))
            {
                path.Append('/');
                if (filled >= parameters.Count || segment != "{" + parameters[filled] + "}")
                {
                    path.Append(segment);
                    continue;
                }

                string name = parameters[filled];
                string? value = named?.FirstOrDefault(p => String.Equals(p.Key, name, StringComparison.OrdinalIgnoreCase)).Value;
                if (filled == 0) value = FirstFilled(value, id);
                if (String.IsNullOrWhiteSpace(value)) throw new ArgumentException((filled == 0 ? "id" : "path." + name) + " is required.");
                // A dot segment would be folded into the path and reach another route.
                if (value == "." || value == "..") throw new ArgumentException((filled == 0 ? "id" : "path." + name) + " is not valid.");
                path.Append(Uri.EscapeDataString(value));
                filled++;
            }

            return path.ToString();
        }

        private static string? FirstFilled(string? first, string? second)
        {
            if (!String.IsNullOrWhiteSpace(first)) return first;
            return String.IsNullOrWhiteSpace(second) ? null : second;
        }

        private static string? ShortcutText(string? field, WebSocketCommand message, JsonObject data)
        {
            if (field == null) return null;
            if (field.StartsWith(_DataPrefix, StringComparison.Ordinal)) return TextOf(data[field.Substring(_DataPrefix.Length)]);
            return TextOf(ShortcutValue(field, message));
        }

        private static JsonNode? ShortcutValue(string field, WebSocketCommand message)
        {
            switch (field)
            {
                case "status": return message.Status == null ? null : JsonValue.Create(message.Status);
                case "captainId": return message.CaptainId == null ? null : JsonValue.Create(message.CaptainId);
                case "lines": return message.Lines == null ? null : JsonValue.Create(message.Lines.Value);
                case "offset": return message.Offset == null ? null : JsonValue.Create(message.Offset.Value);
                default: throw new InvalidOperationException("Message field " + field + " is not declared.");
            }
        }

        private static void AddShortcuts(JsonObject target, IReadOnlyList<string> fields, WebSocketCommand message)
        {
            foreach (string field in fields)
            {
                JsonNode? value = ShortcutValue(field, message);
                if (value != null) target[field] = value;
            }
        }

        private static void AddShortcuts(List<KeyValuePair<string, string>> query, IReadOnlyList<string> fields, WebSocketCommand message)
        {
            foreach (string field in fields)
            {
                string? value = TextOf(ShortcutValue(field, message));
                if (value != null) query.Add(new KeyValuePair<string, string>(field, value));
            }
        }

        private static void CopyInto(JsonObject target, JsonObject source)
        {
            foreach (KeyValuePair<string, JsonNode?> member in source)
            {
                // Names match without case, as the routes read them: the later value wins whatever its spelling.
                string? existing = target.Select(m => m.Key).FirstOrDefault(k => String.Equals(k, member.Key, StringComparison.OrdinalIgnoreCase));
                if (existing != null) target.Remove(existing);
                target[member.Key] = member.Value?.DeepClone();
            }
        }

        private static void AddQuery(List<KeyValuePair<string, string>> query, JsonObject? source, HashSet<string>? consumed)
        {
            if (source == null) return;
            foreach (KeyValuePair<string, JsonNode?> member in source)
            {
                if (member.Value == null || (consumed != null && consumed.Contains(member.Key))) continue;
                string value = member.Value is JsonArray array
                    ? String.Join(",", array.Select(item => TextOf(item) ?? String.Empty))
                    : TextOf(member.Value) ?? String.Empty;
                query.RemoveAll(q => String.Equals(q.Key, member.Key, StringComparison.OrdinalIgnoreCase));
                query.Add(new KeyValuePair<string, string>(member.Key, value));
            }
        }

        private static string? TextOf(JsonNode? node)
        {
            if (node == null) return null;
            if (node is not JsonValue value) throw new ArgumentException("A value of the path or the query string must be text, a number or a boolean.");
            if (value.GetValueKind() == JsonValueKind.String) return value.GetValue<string>();
            return value.ToJsonString();
        }

        private static string QueryString(List<KeyValuePair<string, string>> query)
        {
            return String.Join("&", query.Select(q => Uri.EscapeDataString(q.Key) + "=" + Uri.EscapeDataString(q.Value)));
        }

        #endregion
    }
}
