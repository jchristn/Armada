namespace Armada.Core.Protocol
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Payload of an Antigravity <c>step_update</c> event: one step of the conversation (the user input, an agent
    /// response, or a tool step) as it becomes active and completes.
    /// </summary>
    public class AntigravityStepUpdate
    {
        #region Public-Members

        /// <summary>step_type of the user's prompt.</summary>
        public const string StepTypeUserInput = "user_input";

        /// <summary>step_type of the agent's reply text.</summary>
        public const string StepTypeAgentResponse = "agent_response";

        /// <summary>state of a step that is still running.</summary>
        public const string StateActive = "ACTIVE";

        /// <summary>state of a completed step.</summary>
        public const string StateDone = "DONE";

        /// <summary>
        /// Conversation identifier, or null.
        /// </summary>
        [JsonPropertyName("conversation_id")]
        public string? ConversationId { get; set; } = null;

        /// <summary>
        /// Zero-based step index, or null.
        /// </summary>
        [JsonPropertyName("step_index")]
        public int? StepIndex { get; set; } = null;

        /// <summary>
        /// Step state (ACTIVE or DONE), or null.
        /// </summary>
        [JsonPropertyName("state")]
        public string? State { get; set; } = null;

        /// <summary>
        /// Step type (user_input, agent_response, or a tool step), or null.
        /// </summary>
        [JsonPropertyName("step_type")]
        public string? StepType { get; set; } = null;

        /// <summary>
        /// Reply text added by this update, or null.
        /// </summary>
        [JsonPropertyName("text_delta")]
        public string? TextDelta { get; set; } = null;

        /// <summary>
        /// Step duration in seconds when the step is done, or null.
        /// </summary>
        [JsonPropertyName("duration_seconds")]
        public double? DurationSeconds { get; set; } = null;

        /// <summary>
        /// Token usage of the step when it is done, or null.
        /// </summary>
        [JsonPropertyName("usage")]
        public AntigravityUsage? Usage { get; set; } = null;

        #endregion
    }
}
