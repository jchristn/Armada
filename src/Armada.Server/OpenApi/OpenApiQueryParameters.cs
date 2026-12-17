namespace Armada.Server.OpenApi
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json.Nodes;
    using Armada.Core.Models;
    using WatsonWebserver.Core.OpenApi;

    /// <summary>
    /// Corrects the query parameters of an operation where the routes declare less than they read: a name that means the
    /// same on every route gets its type, where a route left it a string, and a list gets the paging parameters of
    /// <see cref="OpenApiPaging"/>, which every list reads.
    /// </summary>
    public static class OpenApiQueryParameters
    {
        #region Public-Members

        /// <summary>
        /// Type of each name that means the same on every route, for names whose value is not text.
        /// </summary>
        public static IReadOnlyDictionary<string, string> Types { get; } = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "active", "boolean" },
            { "admiralHostOnly", "boolean" },
            { "cascade", "boolean" },
            { "excludeReadRequests", "boolean" },
            { "includeBlockers", "boolean" },
            { "includeUsage", "boolean" },
            { "isSuccess", "boolean" },
            { "maxResults", "integer" },
            { "minSalience", "number" },
            { "open", "boolean" },
            { "postmortemOnly", "boolean" },
            { "purge", "boolean" },
            { "refresh", "boolean" },
            { OpenApiPaging.Skip, "integer" },
            { "unbind", "boolean" },
            { "windowDays", "integer" }
        };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Correct the parameters of one operation.
        /// </summary>
        /// <param name="method">Upper-case HTTP method.</param>
        /// <param name="operation">The operation, changed in place.</param>
        /// <param name="metadata">What the route declares.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static void Complete(string method, JsonObject operation, OpenApiRouteMetadata metadata)
        {
            ArgumentNullException.ThrowIfNull(method);
            ArgumentNullException.ThrowIfNull(operation);
            ArgumentNullException.ThrowIfNull(metadata);

            JsonArray parameters = operation["parameters"] as JsonArray ?? new JsonArray();
            foreach (JsonObject parameter in parameters.OfType<JsonObject>().Where(IsQuery))
            {
                if (Types.TryGetValue(NameOf(parameter), out string? type) && parameter["schema"]?["type"]?.GetValue<string>() == "string")
                    parameter["schema"] = SchemaOf(type);
            }

            if (method == "GET" && AnswersWithList(metadata))
            {
                foreach (KeyValuePair<string, string> parameter in OpenApiPaging.Describe()) AddMissing(parameters, parameter.Key, parameter.Value);
            }

            if (parameters.Count > 0 && parameters.Parent == null) operation["parameters"] = parameters;
        }

        #endregion

        #region Private-Methods

        private static bool AnswersWithList(OpenApiRouteMetadata metadata)
        {
            if (metadata.Responses == null || !metadata.Responses.TryGetValue("200", out OpenApiResponseMetadata? answer) || answer.Content == null) return false;
            return answer.Content.Values.Any(media => media.Schema is OpenApiTypedSchema typed
                && typed.BodyType.IsGenericType
                && typed.BodyType.GetGenericTypeDefinition() == typeof(EnumerationResult<>));
        }

        private static void AddMissing(JsonArray parameters, string name, string description)
        {
            if (parameters.OfType<JsonObject>().Any(p => IsQuery(p) && NameOf(p) == name)) return;
            parameters.Add(new JsonObject
            {
                ["name"] = name,
                ["in"] = "query",
                ["description"] = description,
                ["schema"] = SchemaOf(Types.TryGetValue(name, out string? type) ? type : "string")
            });
        }

        private static bool IsQuery(JsonObject parameter)
        {
            return parameter["in"]?.GetValue<string>() == "query";
        }

        private static string NameOf(JsonObject parameter)
        {
            return parameter["name"]!.GetValue<string>();
        }

        private static JsonObject SchemaOf(string type)
        {
            JsonObject schema = new JsonObject { ["type"] = type };
            if (type == "integer") schema["format"] = "int32";
            if (type == "number") schema["format"] = "double";
            return schema;
        }

        #endregion
    }
}
