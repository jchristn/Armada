namespace Armada.Core.Services.Contracts
{
    using System.Collections.Generic;
    using System.Text.Json.Nodes;
    using System.Text.Json.Serialization;

    /// <summary>
    /// The part of JSON Schema an employee's input and result schemas may use (AG-6.13, docs/DUTIES.md): type, properties,
    /// required, additionalProperties as true or false, items, enum, minLength, maxLength, minItems, maxItems, minimum,
    /// maximum and pattern. Composition and references are refused when the schema is saved.
    /// </summary>
    public sealed class JsonSchemaNode
    {
        /// <summary>
        /// A type name, or a list of them.
        /// </summary>
        [JsonPropertyName("type")]
        public JsonNode? Type { get; set; } = null;

        /// <summary>
        /// Schemas of an object's properties.
        /// </summary>
        [JsonPropertyName("properties")]
        public Dictionary<string, JsonSchemaNode>? Properties { get; set; } = null;

        /// <summary>
        /// Properties an object must have.
        /// </summary>
        [JsonPropertyName("required")]
        public List<string>? Required { get; set; } = null;

        /// <summary>
        /// Whether an object may have properties the schema does not name.
        /// </summary>
        [JsonPropertyName("additionalProperties")]
        public bool? AdditionalProperties { get; set; } = null;

        /// <summary>
        /// Schema of each item of an array.
        /// </summary>
        [JsonPropertyName("items")]
        public JsonSchemaNode? Items { get; set; } = null;

        /// <summary>
        /// The values allowed.
        /// </summary>
        [JsonPropertyName("enum")]
        public List<JsonNode?>? Enum { get; set; } = null;

        /// <summary>
        /// Shortest string.
        /// </summary>
        [JsonPropertyName("minLength")]
        public int? MinLength { get; set; } = null;

        /// <summary>
        /// Longest string.
        /// </summary>
        [JsonPropertyName("maxLength")]
        public int? MaxLength { get; set; } = null;

        /// <summary>
        /// Fewest items.
        /// </summary>
        [JsonPropertyName("minItems")]
        public int? MinItems { get; set; } = null;

        /// <summary>
        /// Most items.
        /// </summary>
        [JsonPropertyName("maxItems")]
        public int? MaxItems { get; set; } = null;

        /// <summary>
        /// Smallest number.
        /// </summary>
        [JsonPropertyName("minimum")]
        public decimal? Minimum { get; set; } = null;

        /// <summary>
        /// Largest number.
        /// </summary>
        [JsonPropertyName("maximum")]
        public decimal? Maximum { get; set; } = null;

        /// <summary>
        /// A regular expression a string must match.
        /// </summary>
        [JsonPropertyName("pattern")]
        public string? Pattern { get; set; } = null;

        /// <summary>
        /// Every other keyword, kept so that an unsupported one can be named.
        /// </summary>
        [JsonExtensionData]
        public JsonObject? Other { get; set; } = null;
    }
}
