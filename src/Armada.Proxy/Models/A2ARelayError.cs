namespace Armada.Proxy.Models
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What an A2A caller reads when the proxy refuses, in the shape an Admiral uses.
    /// </summary>
    public class A2ARelayError
    {
        /// <summary>
        /// Error code, from the Admiral's error catalog.
        /// </summary>
        [JsonPropertyName("code")]
        public string Code { get; set; } = "";

        /// <summary>
        /// The message.
        /// </summary>
        [JsonPropertyName("message")]
        public string Message { get; set; } = "";
    }
}
