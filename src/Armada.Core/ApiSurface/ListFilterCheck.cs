namespace Armada.Core.ApiSurface
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Reflection;
    using System.Text.Json;
    using System.Text.Json.Nodes;

    /// <summary>
    /// Finds the first filter of a list request that its list does not declare. A querystring name counts whatever its value;
    /// a body member counts unless it is null or the default of the list's query type, because the typed clients send every
    /// member of the type they were given.
    /// </summary>
    public static class ListFilterCheck
    {
        #region Public-Methods

        /// <summary>
        /// Check one request.
        /// </summary>
        /// <param name="list">The list the request reached.</param>
        /// <param name="method">GET or POST.</param>
        /// <param name="queryNames">Names in the querystring.</param>
        /// <param name="body">JSON body, or null.</param>
        /// <param name="options">Options the routes read bodies with.</param>
        /// <returns>The refusal, or null when every name is declared.</returns>
        /// <exception cref="ArgumentNullException">Thrown when list, method, queryNames or options is null.</exception>
        public static UnknownFilterNotice? Find(ListDeclaration list, string method, IEnumerable<string> queryNames, string? body, JsonSerializerOptions options)
        {
            if (list == null) throw new ArgumentNullException(nameof(list));
            if (method == null) throw new ArgumentNullException(nameof(method));
            if (queryNames == null) throw new ArgumentNullException(nameof(queryNames));
            if (options == null) throw new ArgumentNullException(nameof(options));

            List<string> declared = list.QueryNames(method);
            foreach (string name in queryNames)
            {
                if (String.IsNullOrEmpty(name)) continue;
                if (!declared.Contains(name, StringComparer.OrdinalIgnoreCase)) return Notice(list.Label(method), name, "querystring", declared);
            }

            if (!String.Equals(method, "POST", StringComparison.OrdinalIgnoreCase) || String.IsNullOrWhiteSpace(body)) return null;
            JsonObject? members;
            try
            {
                members = JsonNode.Parse(body) as JsonObject;
            }
            catch (JsonException)
            {
                // The route reports a body that is not JSON.
                return null;
            }

            if (members == null) return null;
            List<string> bodyNames = list.BodyNames();
            foreach (KeyValuePair<string, JsonNode?> member in members)
            {
                if (member.Value == null || bodyNames.Contains(member.Key, StringComparer.OrdinalIgnoreCase)) continue;
                if (IsDefault(list.QueryType, member.Key, member.Value, options)) continue;
                return Notice(list.Label(method), member.Key, "body", bodyNames);
            }

            return null;
        }

        /// <summary>
        /// The notice for a name a list does not take.
        /// </summary>
        /// <param name="list">The list.</param>
        /// <param name="filter">The name as sent.</param>
        /// <param name="carrier">querystring, body or arguments.</param>
        /// <param name="declared">The names the list takes there.</param>
        /// <returns>Notice.</returns>
        public static UnknownFilterNotice Notice(string list, string filter, string carrier, IEnumerable<string> declared)
        {
            return new UnknownFilterNotice { List = list, Filter = filter, Carrier = carrier, Declared = declared.ToList() };
        }

        #endregion

        #region Private-Methods

        private static bool IsDefault(Type type, string name, JsonNode value, JsonSerializerOptions options)
        {
            PropertyInfo? property = ListQueryMembers.Find(type, name);
            if (property == null) return false;
            try
            {
                JsonObject single = new JsonObject { [name] = value.DeepClone() };
                object? sent = JsonSerializer.Deserialize(single.ToJsonString(), type, options);
                object? fresh = Activator.CreateInstance(type);
                if (sent == null || fresh == null) return false;
                return JsonSerializer.Serialize(property.GetValue(sent), options) == JsonSerializer.Serialize(property.GetValue(fresh), options);
            }
            catch (JsonException)
            {
                // The route reports a value of the wrong type.
                return true;
            }
            catch (ArgumentException)
            {
                // A setter refused the value: the route reports it.
                return true;
            }
        }

        #endregion
    }
}
