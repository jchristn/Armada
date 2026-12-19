namespace Armada.Server.A2A
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// A JSON-RPC answer that is an error. Its id is the request's, a string or a number, and null when the request could not
    /// be read.
    /// </summary>
    public sealed class A2ARpcErrorAnswer
    {
        /// <summary>
        /// JSON-RPC version.
        /// </summary>
        [JsonPropertyName("jsonrpc")]
        public string JsonRpc { get; set; } = "2.0";

        /// <summary>
        /// The error.
        /// </summary>
        [JsonPropertyName("error")]
        public A2AErrorDetails? Error { get; set; } = null;

        /// <summary>
        /// The request's id.
        /// </summary>
        [JsonPropertyName("id")]
        public object? Id { get; set; } = null;
    }
}
