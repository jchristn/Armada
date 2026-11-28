namespace Armada.Runtimes.Logins
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// One endpoint of a Mux <c>endpoints.json</c>, read only to check an import's shape. Not thread safe.
    /// </summary>
    public sealed class MuxEndpointEntry
    {
        /// <summary>
        /// Endpoint name.
        /// </summary>
        [JsonPropertyName("name")]
        public string? Name { get; set; } = null;

        /// <summary>
        /// Adapter type (for example openai or anthropic).
        /// </summary>
        [JsonPropertyName("adapterType")]
        public string? AdapterType { get; set; } = null;

        /// <summary>
        /// Model.
        /// </summary>
        [JsonPropertyName("model")]
        public string? Model { get; set; } = null;
    }
}
