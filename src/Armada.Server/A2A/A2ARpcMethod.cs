namespace Armada.Server.A2A
{
    using System;
    using System.Text.Json;
    using System.Text.Json.Serialization;

    /// <summary>
    /// The method of a JSON-RPC request, read before the endpoint handles it.
    /// </summary>
    public sealed class A2ARpcMethod
    {
        /// <summary>
        /// Method name.
        /// </summary>
        [JsonPropertyName("method")]
        public string? Method { get; set; } = null;

        /// <summary>
        /// Read the method of a request.
        /// </summary>
        /// <param name="body">Request body.</param>
        /// <returns>The method, or an empty string when the body is not a request.</returns>
        public static string Of(ReadOnlySpan<byte> body)
        {
            try { return body.Length == 0 ? String.Empty : JsonSerializer.Deserialize<A2ARpcMethod>(body)?.Method ?? String.Empty; }
            catch (JsonException) { return String.Empty; }
        }
    }
}
