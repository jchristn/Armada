namespace Armada.Server
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Body of <c>PUT /api/v1/runtime-logins/{id}/api-key</c>: the new API key, sent once and forwarded to the login's
    /// host. The Admiral never stores or returns it, and request history never records this body. Not thread safe.
    /// </summary>
    public class RuntimeLoginApiKeyRequest
    {
        /// <summary>
        /// The API key. Required.
        /// </summary>
        [JsonPropertyName("apiKey")]
        public string? ApiKey { get; set; } = null;
    }
}
