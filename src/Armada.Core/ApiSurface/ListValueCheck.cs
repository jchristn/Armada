namespace Armada.Core.ApiSurface
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Reflection;
    using System.Text.Json;
    using System.Text.Json.Nodes;

    /// <summary>
    /// Finds the first filter of a list request whose value the list cannot read: a status the records do not have, or a
    /// querystring value that is no date, number or name of its type. A blank value counts as not sent.
    /// </summary>
    public static class ListValueCheck
    {
        private const string _Status = "status";

        /// <summary>
        /// Check one request.
        /// </summary>
        /// <param name="list">The list the request reached.</param>
        /// <param name="query">Names and values of the querystring.</param>
        /// <param name="body">JSON body, or null. Only its status is read here: the route reads the other members by type.</param>
        /// <returns>The refusal, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when list or query is null.</exception>
        public static InvalidFilterNotice? Find(ListDeclaration list, IEnumerable<KeyValuePair<string, string>> query, string? body)
        {
            ArgumentNullException.ThrowIfNull(list);
            ArgumentNullException.ThrowIfNull(query);
            foreach (KeyValuePair<string, string> pair in query)
            {
                // The paging fields have a refusal of their own.
                if (ListDeclaration.PagingNames.Contains(pair.Key, StringComparer.OrdinalIgnoreCase)) continue;
                InvalidFilterNotice? found = Check(list, pair.Key, pair.Value);
                if (found != null) return found;
            }

            if (list.StatusType == null || String.IsNullOrWhiteSpace(body)) return null;
            return CheckStatus(list.StatusType, StatusOf(body));
        }

        /// <summary>
        /// Check a status against the statuses of a kind of record.
        /// </summary>
        /// <param name="statuses">The enum of the statuses.</param>
        /// <param name="value">Value, or null.</param>
        /// <returns>The refusal, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when statuses is null.</exception>
        public static InvalidFilterNotice? CheckStatus(Type statuses, string? value)
        {
            ArgumentNullException.ThrowIfNull(statuses);
            return Read(statuses, _Status, value);
        }

        private static InvalidFilterNotice? Check(ListDeclaration list, string name, string value)
        {
            string member = list.Filters.FirstOrDefault(f => String.Equals(f.Name, name, StringComparison.OrdinalIgnoreCase))?.AliasOf ?? name;
            if (list.StatusType != null && String.Equals(member, _Status, StringComparison.OrdinalIgnoreCase)) return Read(list.StatusType, name, value);
            PropertyInfo? property = ListQueryMembers.Find(list.QueryType, member);
            if (property == null) return null;
            return Read(Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType, name, value);
        }

        /// <summary>
        /// Check one value against the type its filter has.
        /// </summary>
        /// <param name="type">An enum, DateTime, or a whole number; any other type takes every text.</param>
        /// <param name="name">Filter, as the caller spelled it.</param>
        /// <param name="value">Value, or null.</param>
        /// <returns>The refusal, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when type is null.</exception>
        public static InvalidFilterNotice? Read(Type type, string name, string? value)
        {
            ArgumentNullException.ThrowIfNull(type);
            if (String.IsNullOrWhiteSpace(value)) return null;
            string? expected = null;
            if (type.IsEnum)
            {
                List<string> names = Enum.GetNames(type).ToList();
                if (!Enum.TryParse(type, value.Trim(), true, out object? parsed) || !Enum.IsDefined(type, parsed!))
                    expected = names.Count == 1 ? names[0] : "one of " + String.Join(", ", names.Take(names.Count - 1)) + " or " + names[names.Count - 1];
            }
            else if (type == typeof(DateTime))
            {
                if (!DateTime.TryParse(value, out DateTime _)) expected = "an ISO 8601 date and time, such as 2026-12-19T08:00:00Z";
            }
            else if (type == typeof(int) || type == typeof(long))
            {
                if (!Int64.TryParse(value, out long _)) expected = "a whole number";
            }

            return expected == null ? null : new InvalidFilterNotice { Filter = name, Value = value, Expected = expected };
        }

        private static string? StatusOf(string body)
        {
            try
            {
                if (JsonNode.Parse(body) is not JsonObject members) return null;
                JsonNode? status = members.FirstOrDefault(m => String.Equals(m.Key, _Status, StringComparison.OrdinalIgnoreCase)).Value;
                return status is JsonValue single && single.TryGetValue(out string? text) ? text : null;
            }
            catch (Exception ex) when (ex is JsonException || ex is ArgumentException)
            {
                // The route reports a body that is not JSON.
                return null;
            }
        }
    }
}
