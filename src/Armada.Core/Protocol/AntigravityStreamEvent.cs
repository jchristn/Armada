namespace Armada.Core.Protocol
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json.Serialization;

    /// <summary>
    /// One line of <c>agy --print --output-format stream-json</c> output (verified on <c>agy</c> 1.5.18), discriminated by
    /// <c>event</c>: <c>init</c>, <c>step_update</c> or <c>result</c>. Only lines whose <c>event</c> is one of these
    /// (<see cref="KnownEvents"/>) are protocol events; any other line (including JSON a model printed) is not.
    /// </summary>
    public class AntigravityStreamEvent
    {
        #region Public-Members

        /// <summary>init (opens the run).</summary>
        public const string EventInit = "init";

        /// <summary>step_update (a step became active, streamed text, or completed).</summary>
        public const string EventStepUpdate = "step_update";

        /// <summary>result (terminal event with the final reply or the error).</summary>
        public const string EventResult = "result";

        /// <summary>
        /// The Antigravity stream event names.
        /// </summary>
        public static readonly IReadOnlySet<string> KnownEvents = new HashSet<string>(StringComparer.Ordinal)
        {
            EventInit, EventStepUpdate, EventResult
        };

        /// <summary>
        /// Event name.
        /// </summary>
        [JsonPropertyName("event")]
        public string? Event { get; set; } = null;

        /// <summary>
        /// Conversation identifier carried at the top level of an init event, or null.
        /// </summary>
        [JsonPropertyName("conversation_id")]
        public string? ConversationId { get; set; } = null;

        /// <summary>
        /// Init payload, or null.
        /// </summary>
        [JsonPropertyName("init")]
        public AntigravityInit? Init { get; set; } = null;

        /// <summary>
        /// Step update payload, or null.
        /// </summary>
        [JsonPropertyName("step_update")]
        public AntigravityStepUpdate? StepUpdate { get; set; } = null;

        /// <summary>
        /// Result payload, or null.
        /// </summary>
        [JsonPropertyName("result")]
        public AntigravityResult? Result { get; set; } = null;

        /// <summary>
        /// Reply text added by an agent_response step update, or null for any other event.
        /// </summary>
        [JsonIgnore]
        public string? ReplyTextDelta
        {
            get
            {
                if (!String.Equals(Event, EventStepUpdate, StringComparison.Ordinal) || StepUpdate == null) return null;
                if (!String.Equals(StepUpdate.StepType, AntigravityStepUpdate.StepTypeAgentResponse, StringComparison.Ordinal)) return null;
                return String.IsNullOrEmpty(StepUpdate.TextDelta) ? null : StepUpdate.TextDelta;
            }
        }

        /// <summary>
        /// The terminal result of a result event, or null for any other event.
        /// </summary>
        [JsonIgnore]
        public AntigravityResult? TerminalResult => String.Equals(Event, EventResult, StringComparison.Ordinal) ? Result : null;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Try to parse one stdout line as an Antigravity stream event.
        /// </summary>
        /// <param name="line">Raw line.</param>
        /// <param name="value">The event, or null.</param>
        /// <returns>True when the line is an Antigravity protocol event.</returns>
        public static bool TryParse(string? line, out AntigravityStreamEvent? value)
        {
            if (RuntimeStreamJson.TryDeserializeLine<AntigravityStreamEvent>(line, out value)
                && value!.Event != null && KnownEvents.Contains(value.Event))
                return true;

            value = null;
            return false;
        }

        #endregion
    }
}
