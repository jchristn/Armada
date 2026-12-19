namespace Armada.Server.A2A
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json.Serialization;

    /// <summary>
    /// One entry of an A2A error's details: <c>google.rpc.ErrorInfo</c> in its JSON form (A2A 1.0, sections 9.5 and 11.6).
    /// JSON-RPC carries the entries in <c>error.data</c>, HTTP+JSON in <c>error.details</c>. Armada's error code is the
    /// metadata value <c>armadaCode</c>.
    /// </summary>
    public sealed class A2AErrorInfo
    {
        /// <summary>
        /// The entry's type.
        /// </summary>
        [JsonPropertyName("@type")]
        public string Type { get; set; } = A2AErrors.ErrorInfoType;

        /// <summary>
        /// The A2A error, such as TASK_NOT_FOUND.
        /// </summary>
        [JsonPropertyName("reason")]
        public string Reason { get; set; } = "";

        /// <summary>
        /// Whose reason it is.
        /// </summary>
        [JsonPropertyName("domain")]
        public string Domain { get; set; } = A2AErrors.Domain;

        /// <summary>
        /// Details, all strings.
        /// </summary>
        [JsonPropertyName("metadata")]
        public Dictionary<string, string> Metadata { get; set; } = new Dictionary<string, string>(StringComparer.Ordinal);
    }
}
