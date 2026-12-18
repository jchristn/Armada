namespace Armada.Server.A2A
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// The body of an A2A answer the Admiral gives before Voltaic sees the request: no credential, a bad one, or nothing at
    /// the address.
    /// </summary>
    public sealed class A2AHostError
    {
        /// <summary>
        /// Armada's error code.
        /// </summary>
        [JsonPropertyName("code")]
        public string Code { get; set; } = "";

        /// <summary>
        /// What happened.
        /// </summary>
        [JsonPropertyName("message")]
        public string Message { get; set; } = "";
    }
}
