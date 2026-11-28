namespace Armada.Core.Protocol
{
    using System;
    using System.Text.Json.Serialization;

    /// <summary>
    /// Payload of the terminal Antigravity <c>result</c> event (also the whole document of <c>--output-format json</c>).
    /// </summary>
    public class AntigravityResult
    {
        #region Public-Members

        /// <summary>status of a completed run.</summary>
        public const string StatusSuccess = "SUCCESS";

        /// <summary>status of a failed run.</summary>
        public const string StatusError = "ERROR";

        /// <summary>
        /// Conversation identifier, or null (empty when the run failed before a conversation started).
        /// </summary>
        [JsonPropertyName("conversation_id")]
        public string? ConversationId { get; set; } = null;

        /// <summary>
        /// Run status (SUCCESS or ERROR), or null.
        /// </summary>
        [JsonPropertyName("status")]
        public string? Status { get; set; } = null;

        /// <summary>
        /// The agent's final reply, or null.
        /// </summary>
        [JsonPropertyName("response")]
        public string? Response { get; set; } = null;

        /// <summary>
        /// Error text of a failed run, or null.
        /// </summary>
        [JsonPropertyName("error")]
        public string? Error { get; set; } = null;

        /// <summary>
        /// Why a failed run finished (for example "error"), or null.
        /// </summary>
        [JsonPropertyName("finished_reason")]
        public string? FinishedReason { get; set; } = null;

        /// <summary>
        /// Run duration in seconds, or null.
        /// </summary>
        [JsonPropertyName("duration_seconds")]
        public double? DurationSeconds { get; set; } = null;

        /// <summary>
        /// Number of model turns, or null.
        /// </summary>
        [JsonPropertyName("num_turns")]
        public int? NumTurns { get; set; } = null;

        /// <summary>
        /// Token usage of the whole run, or null.
        /// </summary>
        [JsonPropertyName("usage")]
        public AntigravityUsage? Usage { get; set; } = null;

        /// <summary>
        /// True when the run completed successfully.
        /// </summary>
        [JsonIgnore]
        public bool IsSuccess => String.Equals(Status, StatusSuccess, StringComparison.Ordinal);

        /// <summary>
        /// True when the run failed.
        /// </summary>
        [JsonIgnore]
        public bool IsError => String.Equals(Status, StatusError, StringComparison.Ordinal);

        #endregion
    }
}
