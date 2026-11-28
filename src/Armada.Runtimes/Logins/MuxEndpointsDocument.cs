namespace Armada.Runtimes.Logins
{
    using System.Collections.Generic;
    using System.Text.Json.Serialization;

    /// <summary>
    /// A Mux <c>endpoints.json</c>, read only to check an import's shape: at least one endpoint with a name, an adapter type
    /// and a model. Not thread safe.
    /// </summary>
    public sealed class MuxEndpointsDocument
    {
        /// <summary>
        /// Endpoints.
        /// </summary>
        [JsonPropertyName("endpoints")]
        public List<MuxEndpointEntry>? Endpoints { get; set; } = null;
    }
}
