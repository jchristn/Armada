namespace Armada.Server.A2A
{
    using System.Collections.Generic;
    using System.Text.Json.Serialization;

    /// <summary>
    /// The error object of an A2A answer, in either binding: <c>data</c> is JSON-RPC's, <c>status</c> and <c>details</c> are
    /// HTTP+JSON's.
    /// </summary>
    public sealed class A2AErrorDetails
    {
        /// <summary>
        /// JSON-RPC error code, or HTTP status.
        /// </summary>
        [JsonPropertyName("code")]
        public int Code { get; set; } = 0;

        /// <summary>
        /// Canonical status of HTTP+JSON, such as NOT_FOUND.
        /// </summary>
        [JsonPropertyName("status")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Status { get; set; } = null;

        /// <summary>
        /// What happened.
        /// </summary>
        [JsonPropertyName("message")]
        public string Message { get; set; } = "";

        /// <summary>
        /// Details of JSON-RPC.
        /// </summary>
        [JsonPropertyName("data")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonConverter(typeof(A2AErrorInfoListConverter))]
        public List<A2AErrorInfo>? Data { get; set; } = null;

        /// <summary>
        /// Details of HTTP+JSON.
        /// </summary>
        [JsonPropertyName("details")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonConverter(typeof(A2AErrorInfoListConverter))]
        public List<A2AErrorInfo>? Details { get; set; } = null;
    }
}
