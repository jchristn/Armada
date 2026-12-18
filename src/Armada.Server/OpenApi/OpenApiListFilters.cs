namespace Armada.Server.OpenApi
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Reflection;
    using System.Text.Json.Nodes;
    using Armada.Core.ApiSurface;
    using Armada.Server.Routes;

    /// <summary>
    /// Declares the query parameters of every list from <see cref="ListFilterCatalog"/>: the names a list takes are its
    /// parameters, a name it does not take is not, and the body of a POST list says which of its members count.
    /// </summary>
    public static class OpenApiListFilters
    {
        #region Public-Methods

        /// <summary>
        /// Declare the filters of one operation, when it is a list.
        /// </summary>
        /// <param name="method">Upper-case HTTP method.</param>
        /// <param name="template">Route template as the document spells it.</param>
        /// <param name="operation">The operation, changed in place.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static void Complete(string method, string template, JsonObject operation)
        {
            ArgumentNullException.ThrowIfNull(method);
            ArgumentNullException.ThrowIfNull(template);
            ArgumentNullException.ThrowIfNull(operation);
            ListDeclaration? list = ListFilterCatalog.Find(method, template);
            if (list == null) return;

            JsonArray parameters = operation["parameters"] as JsonArray ?? new JsonArray();
            List<string> names = list.QueryNames(method);
            foreach (JsonObject parameter in parameters.OfType<JsonObject>().Where(p => p["in"]?.GetValue<string>() == "query").ToList())
            {
                if (!names.Contains(parameter["name"]!.GetValue<string>(), StringComparer.OrdinalIgnoreCase)) parameters.Remove(parameter);
            }

            Dictionary<string, string> paging = OpenApiPaging.Describe().ToDictionary(p => p.Key, p => p.Value, StringComparer.Ordinal);
            foreach (string name in names)
            {
                if (parameters.OfType<JsonObject>().Any(p => p["in"]?.GetValue<string>() == "query" && String.Equals(p["name"]?.GetValue<string>(), name, StringComparison.OrdinalIgnoreCase))) continue;
                ListFilter? filter = list.Filters.FirstOrDefault(f => String.Equals(f.Name, name, StringComparison.OrdinalIgnoreCase));
                string description = paging.TryGetValue(name, out string? text) ? text : Describe(filter, name);
                parameters.Add(new JsonObject
                {
                    ["name"] = name,
                    ["in"] = "query",
                    ["description"] = description,
                    ["schema"] = SchemaOf(list, filter?.AliasOf ?? name)
                });
            }

            if (parameters.Count > 0 && parameters.Parent == null) operation["parameters"] = parameters;
            if (method == "POST" && operation["requestBody"] is JsonObject body)
            {
                List<string> members = list.BodyNames();
                string takes = members.Count == 0 ? "It takes no members." : "It takes " + String.Join(", ", members) + ".";
                string before = body["description"]?.GetValue<string>() ?? String.Empty;
                body["description"] = (before.Length > 0 ? before.TrimEnd('.') + ". " : String.Empty) + takes
                    + " Any other member that is not null or its default is refused with UnknownFilter.";
            }
        }

        #endregion

        #region Private-Methods

        private static string Describe(ListFilter? filter, string name)
        {
            if (filter?.AliasOf != null) return "Another name for " + filter.AliasOf;
            if (name == "order") return "CreatedDescending (default) or CreatedAscending";
            if (name == "createdAfter") return "Only records created after this time (ISO 8601)";
            if (name == "createdBefore") return "Only records created before this time (ISO 8601)";
            if (name == "tenantId") return "Tenant filter for a global administrator";
            if (name == "userId") return "Owner filter for an administrator";
            return "Filter: " + name;
        }

        private static JsonObject SchemaOf(ListDeclaration list, string name)
        {
            PropertyInfo? property = ListQueryMembers.Find(list.QueryType, name);
            Type type = property == null ? typeof(string) : Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
            if (type == typeof(bool)) return new JsonObject { ["type"] = "boolean" };
            if (type == typeof(int) || type == typeof(long)) return new JsonObject { ["type"] = "integer", ["format"] = type == typeof(int) ? "int32" : "int64" };
            if (type == typeof(double) || type == typeof(decimal)) return new JsonObject { ["type"] = "number", ["format"] = "double" };
            if (type == typeof(DateTime)) return new JsonObject { ["type"] = "string", ["format"] = "date-time" };
            if (type.IsEnum) return new JsonObject { ["type"] = "string", ["enum"] = new JsonArray(Enum.GetNames(type).Select(n => (JsonNode?)n).ToArray()) };
            return new JsonObject { ["type"] = "string" };
        }

        #endregion
    }
}
