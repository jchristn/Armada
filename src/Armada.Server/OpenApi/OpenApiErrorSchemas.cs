namespace Armada.Server.OpenApi
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json.Nodes;
    using Armada.Core.Enums;
    using Armada.Core.Errors;
    using WatsonWebserver.Core;

    /// <summary>
    /// The error body every REST route answers with, as component schemas: one component for the two .NET types that have
    /// the same fields, and the codes of <see cref="ErrorCodeRegistry"/> with their meaning.
    /// </summary>
    public static class OpenApiErrorSchemas
    {
        /// <summary>
        /// Component name of the error body.
        /// </summary>
        public const string ErrorBody = "ApiErrorResponse";

        /// <summary>
        /// Component name of the structured detail of an error.
        /// </summary>
        public const string ErrorData = "ApiErrorData";

        /// <summary>
        /// Component name of the error categories (one for each error status).
        /// </summary>
        public const string ErrorCategory = "ApiErrorCategory";

        /// <summary>
        /// Component name of the registered codes.
        /// </summary>
        public const string CodeList = "ErrorCode";

        // A category, which black box routes also send as the code of a wrong argument.
        private const string _ArgumentCode = "InvalidArgument";

        /// <summary>
        /// Add the error components.
        /// </summary>
        /// <param name="components">Components to add to.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="components"/> is null.</exception>
        public static void AddTo(OpenApiComponentSchemas components)
        {
            ArgumentNullException.ThrowIfNull(components);

            IEnumerable<string> categories = Enum.GetValues<ApiResultEnum>().Where(r => (int)r >= 400).Select(r => r.ToString())
                .Concat(Enum.GetNames<ApiStatusErrorCodeEnum>())
                .Distinct();
            components.Schemas[ErrorCategory] = new JsonObject
            {
                ["type"] = "string",
                ["description"] = "What kind of error it is. It always agrees with the HTTP status.",
                ["enum"] = new JsonArray(categories.Select(c => (JsonNode?)c).ToArray())
            };

            List<ErrorCodeEntry> codes = ErrorCodeRegistry.Entries.Where(e => (e.Kind != ErrorCodeKindEnum.Category || e.Code == _ArgumentCode) && e.PlannedBy == null).ToList();
            components.Schemas[CodeList] = new JsonObject
            {
                ["type"] = "string",
                ["description"] = "The exact reason of a refusal, for a program to branch on. A later release may add codes.",
                ["enum"] = new JsonArray(codes.Select(e => (JsonNode?)e.Code).ToArray()),
                ["x-enum-descriptions"] = new JsonArray(codes.Select(e => (JsonNode?)(e.Meaning + " " + e.CallerAction)).ToArray())
            };

            components.Schemas[ErrorData] = new JsonObject
            {
                ["type"] = "object",
                ["description"] = "Structured detail. Code is present when the refusal has a registered code; the other fields depend on the code.",
                ["properties"] = new JsonObject
                {
                    // A client generated from an older document must still read an answer with a code it does not know.
                    ["Code"] = new JsonObject { ["anyOf"] = new JsonArray(OpenApiComponentSchemas.Reference(CodeList), new JsonObject { ["type"] = "string" }) }
                },
                ["additionalProperties"] = true
            };

            JsonObject body = new JsonObject
            {
                ["type"] = "object",
                ["description"] = "The body of every REST error.",
                ["properties"] = new JsonObject
                {
                    ["Error"] = OpenApiComponentSchemas.Reference(ErrorCategory),
                    ["StatusCode"] = new JsonObject { ["type"] = "integer", ["format"] = "int32", ["description"] = "The HTTP status." },
                    ["Description"] = new JsonObject { ["type"] = "string", ["description"] = "Standard description of Error." },
                    ["Message"] = new JsonObject { ["type"] = new JsonArray("string", "null"), ["description"] = "Detail for a person. Not stable: do not parse it." },
                    ["Data"] = new JsonObject { ["anyOf"] = new JsonArray(OpenApiComponentSchemas.Reference(ErrorData), new JsonObject { ["type"] = "null" }) }
                },
                ["required"] = new JsonArray("Error", "StatusCode", "Description")
            };
            components.AddFixed(typeof(ApiErrorResponse), ErrorBody, body);
            components.AddFixed(typeof(ApiStatusErrorResponse), ErrorBody, body);
        }
    }
}
