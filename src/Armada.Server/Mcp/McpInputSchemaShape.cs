namespace Armada.Server.Mcp
{
    using System.Collections.Generic;
    using System.Text.Json;
    using System.Text.Json.Serialization;

    /// <summary>
    /// The top level of a tool's input schema, read only to learn which argument names the tool declares.
    /// </summary>
    public class McpInputSchemaShape
    {
        /// <summary>Declared arguments keyed by name; null when the schema declares none.</summary>
        [JsonPropertyName("properties")]
        public Dictionary<string, JsonElement>? Properties { get; set; } = null;

        /// <summary>The schema's top-level additionalProperties keyword, or null when it is absent.</summary>
        [JsonPropertyName("additionalProperties")]
        public JsonElement? AdditionalProperties { get; set; } = null;
    }
}
