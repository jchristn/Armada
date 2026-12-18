namespace Armada.Server.OpenApi
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Text.Json;
    using System.Text.Json.Nodes;
    using Armada.Core.Authorization;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using WatsonWebserver.Core.OpenApi;
    using WatsonWebserver.Core.Routing;
    using ArmadaConstants = Armada.Core.Constants;

    /// <summary>
    /// Builds the OpenAPI document of the Admiral. Watson writes the document from the route metadata; this class then adds
    /// what that metadata cannot express: the component schemas and the references to them, an operation id for each route,
    /// the security each route declares in <see cref="RouteAuthorizationRegistry"/>, and the error answers every route
    /// shares.
    /// </summary>
    public sealed class OpenApiDocumentComposer
    {
        #region Public-Members

        /// <summary>
        /// Security schemes a caller may use, any one of them, in order of preference.
        /// </summary>
        public static IReadOnlyList<string> SecuritySchemes { get; } = new string[] { "Bearer", "Session" };

        /// <summary>
        /// The component schemas, after <see cref="Compose"/>.
        /// </summary>
        public OpenApiComponentSchemas Components { get; } = new OpenApiComponentSchemas();

        #endregion

        #region Private-Members

        private const string _Json = "application/json";

        private readonly WebserverRoutes _Routes;
        private readonly OpenApiSettings _Settings;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="routes">The registered routes.</param>
        /// <param name="settings">Title, tags and security schemes.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public OpenApiDocumentComposer(WebserverRoutes routes, OpenApiSettings settings)
        {
            _Routes = routes ?? throw new ArgumentNullException(nameof(routes));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the document.
        /// </summary>
        /// <returns>The document.</returns>
        public JsonObject Compose()
        {
            JsonObject document = JsonNode.Parse(new OpenApiDocumentGenerator().Generate(_Routes, _Settings))!.AsObject();
            SortedDictionary<string, OpenApiRouteMetadata> routes = DeclaredRoutes();

            OpenApiErrorSchemas.AddTo(Components);
            // Every response before any request: request components take their names from the response components.
            foreach (KeyValuePair<string, OpenApiRouteMetadata> route in routes) DescribeResponses(OperationOf(document, route.Key), route.Value, NeedsCaller(route.Key));
            foreach (KeyValuePair<string, OpenApiRouteMetadata> route in routes) DescribeRequest(OperationOf(document, route.Key), route.Value);
            foreach (KeyValuePair<string, OpenApiRouteMetadata> route in routes) OpenApiQueryParameters.Complete(route.Key.Split(' ', 2)[0], OperationOf(document, route.Key), route.Value);
            foreach (string route in routes.Keys) OpenApiListFilters.Complete(route.Split(' ', 2)[0], route.Split(' ', 2)[1], OperationOf(document, route));
            foreach (string route in routes.Keys) DescribeIdempotency(OperationOf(document, route), route);
            foreach (string route in routes.Keys) Identify(OperationOf(document, route), route);

            JsonObject schemas = new JsonObject();
            foreach (KeyValuePair<string, JsonObject> schema in Components.Schemas) schemas[schema.Key] = schema.Value.DeepClone();
            document["components"]!.AsObject()["schemas"] = schemas;
            return document;
        }

        #endregion

        #region Private-Methods

        /// <summary>Key: upper-case method, a space, the template as the document spells it.</summary>
        private SortedDictionary<string, OpenApiRouteMetadata> DeclaredRoutes()
        {
            SortedDictionary<string, OpenApiRouteMetadata> result = new SortedDictionary<string, OpenApiRouteMetadata>(StringComparer.Ordinal);
            foreach (RoutingGroup group in new RoutingGroup[] { _Routes.PreAuthentication, _Routes.PostAuthentication })
            {
                foreach (StaticRoute route in group.Static.GetAll()) result[KeyOf(route.Method.ToString(), route.Path)] = route.OpenApiMetadata ?? new OpenApiRouteMetadata();
                foreach (ParameterRoute route in group.Parameter.GetAll()) result[KeyOf(route.Method.ToString(), route.Path)] = route.OpenApiMetadata ?? new OpenApiRouteMetadata();
            }

            return result;
        }

        private static string KeyOf(string method, string path)
        {
            string template = path.Length > 1 ? path.TrimEnd('/') : path;
            return method.ToUpperInvariant() + " " + template.Replace("{*", "{", StringComparison.Ordinal);
        }

        private static JsonObject OperationOf(JsonObject document, string route)
        {
            string[] parts = route.Split(' ', 2);
            return document["paths"]![parts[1]]![parts[0].ToLowerInvariant()]!.AsObject();
        }

        private static bool NeedsCaller(string route)
        {
            string[] parts = route.Split(' ', 2);
            return !RouteAuthorizationRegistry.TryGetByTemplate(parts[0], parts[1], out AuthorizationRequirement? requirement)
                || requirement == null
                || requirement.Level != PermissionLevel.NoAuthRequired;
        }

        private void DescribeResponses(JsonObject operation, OpenApiRouteMetadata metadata, bool needsCaller)
        {
            JsonObject responses = operation["responses"]!.AsObject();
            if (metadata.Responses != null)
            {
                foreach (KeyValuePair<string, OpenApiResponseMetadata> response in metadata.Responses)
                {
                    if (TypedSchemaOf(response.Value.Content) is OpenApiTypedSchema typed)
                        responses[response.Key]!["content"] = JsonContent(ResponseSchema(typed));
                }
            }

            foreach (KeyValuePair<string, JsonNode?> response in responses)
            {
                if (response.Key[0] >= '4' && response.Value!["content"] == null) response.Value["content"] = JsonContent(ErrorReference());
            }

            if (needsCaller)
            {
                if (!responses.ContainsKey("401")) responses["401"] = ErrorResponse("No credential was sent, or it is not valid");
                if (!responses.ContainsKey("403")) responses["403"] = ErrorResponse("The caller lacks the permission");
            }

            if (!responses.ContainsKey("default")) responses["default"] = ErrorResponse("Any other error");
            operation["security"] = needsCaller
                ? new JsonArray(SecuritySchemes.Where(s => _Settings.SecuritySchemes.ContainsKey(s)).Select(s => (JsonNode?)new JsonObject { [s] = new JsonArray() }).ToArray())
                : new JsonArray();
        }

        private JsonObject ResponseSchema(OpenApiTypedSchema typed)
        {
            JsonObject schema = Components.ForResponse(typed.BodyType);
            if (typed.AlternativeType == null) return schema;
            return new JsonObject { ["anyOf"] = new JsonArray(schema, Components.ForResponse(typed.AlternativeType)) };
        }

        private void DescribeRequest(JsonObject operation, OpenApiRouteMetadata metadata)
        {
            if (metadata.RequestBody != null && TypedSchemaOf(metadata.RequestBody.Content) is OpenApiTypedSchema typed)
                operation["requestBody"]!["content"] = JsonContent(Components.ForRequest(typed.BodyType));
        }

        private void DescribeIdempotency(JsonObject operation, string route)
        {
            string[] parts = route.Split(' ', 2);
            if (IdempotencyRegistry.FindRoute(parts[0], parts[1])?.TakesKey != true) return;
            if (operation["parameters"] is not JsonArray parameters)
            {
                parameters = new JsonArray();
                operation["parameters"] = parameters;
            }

            parameters.Add((JsonNode)new JsonObject
            {
                ["name"] = ArmadaConstants.IdempotencyKeyHeader,
                ["in"] = "header",
                ["description"] = "A key the caller chooses for this call. A repeat with the same key and request gets the first answer and runs nothing; another request under the key is 409 IdempotencyConflict.",
                ["required"] = false,
                ["schema"] = new JsonObject { ["type"] = "string", ["maxLength"] = IdempotencyService.MaxKeyLength }
            });
            JsonObject responses = operation["responses"]!.AsObject();
            responses[IdempotencyService.NoticeStatusCode.ToString(CultureInfo.InvariantCulture)] = new JsonObject
            {
                ["description"] = "A repeat under an idempotency key whose first answer is not kept, because it held a credential or was too large. The call took effect once; the body names what it made.",
                ["content"] = JsonContent(Components.ForResponse(typeof(IdempotentReplayNotice)))
            };
        }

        private static void Identify(JsonObject operation, string route)
        {
            string[] parts = route.Split(' ', 2);
            operation["operationId"] = OpenApiOperationId.For(parts[0], parts[1]);
        }

        private static OpenApiTypedSchema? TypedSchemaOf(Dictionary<string, OpenApiMediaTypeMetadata>? content)
        {
            return content != null && content.TryGetValue(_Json, out OpenApiMediaTypeMetadata? media) ? media.Schema as OpenApiTypedSchema : null;
        }

        private static JsonObject JsonContent(JsonObject schema)
        {
            return new JsonObject { [_Json] = new JsonObject { ["schema"] = schema } };
        }

        private static JsonObject ErrorReference()
        {
            return OpenApiComponentSchemas.Reference(OpenApiErrorSchemas.ErrorBody);
        }

        private static JsonObject ErrorResponse(string description)
        {
            return new JsonObject { ["description"] = description, ["content"] = JsonContent(ErrorReference()) };
        }

        #endregion
    }
}
