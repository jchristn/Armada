namespace Armada.Server.A2A
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// An HTTP+JSON answer that is an error (<c>google.rpc.Status</c>).
    /// </summary>
    public sealed class A2AHttpErrorAnswer
    {
        /// <summary>
        /// The error.
        /// </summary>
        [JsonPropertyName("error")]
        public A2AErrorDetails? Error { get; set; } = null;
    }
}
