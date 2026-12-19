namespace Armada.Core.Services
{
    using System.Diagnostics;
    using System.Diagnostics.Metrics;
    using Armada.Core.Enums;

    /// <summary>
    /// <c>armada.sessions.turns.total</c> and <c>armada.sessions.prompt_chars</c> on the Armada meter (AG-5.13): how many
    /// conversation turns continued a harness session, started one, or fell back to a fresh one, and how long their prompts
    /// were, so the saving and its cost can be measured. Labels are the outcome and the runtime.
    /// </summary>
    public static class SessionTelemetry
    {
        /// <summary>
        /// The turn continued the session of the last turn.
        /// </summary>
        public const string OutcomeResumed = "resumed";

        /// <summary>
        /// The turn started a session with the whole prompt.
        /// </summary>
        public const string OutcomeFresh = "fresh";

        /// <summary>
        /// The turn tried to continue a session, could not, and ran fresh.
        /// </summary>
        public const string OutcomeFellBack = "fell_back";

        private static readonly Meter _Meter = new Meter(ArmadaMetrics.MeterName);
        private static readonly Counter<long> _Turns = _Meter.CreateCounter<long>("armada.sessions.turns.total", null, "Conversation turns in a harness session, by outcome and runtime");
        private static readonly Histogram<long> _PromptChars = _Meter.CreateHistogram<long>("armada.sessions.prompt_chars", "{char}", "Characters of the prompt a turn in a harness session sent, by outcome and runtime");

        /// <summary>
        /// Count a turn and its prompt.
        /// </summary>
        /// <param name="outcome">One of the outcome constants.</param>
        /// <param name="runtime">The captain's runtime.</param>
        /// <param name="promptChars">Characters of the prompt sent.</param>
        public static void Turn(string outcome, AgentRuntimeEnum runtime, int promptChars)
        {
            string label = outcome == OutcomeResumed || outcome == OutcomeFresh || outcome == OutcomeFellBack ? outcome : TelemetryLabel.Other;
            TagList tags = new TagList { { "outcome", label }, { "runtime", TelemetryLabel.Name(runtime) } };
            _Turns.Add(1, tags);
            _PromptChars.Record(promptChars < 0 ? 0 : promptChars, tags);
        }
    }
}
