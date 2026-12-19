namespace Test.Shared.Infrastructure.Scenarios
{
    /// <summary>
    /// An answer a person gives in Needs You.
    /// </summary>
    public sealed class ScenarioDecision
    {
        /// <summary>
        /// Kind of the item, such as proposal or escalation.
        /// </summary>
        public string Kind { get; set; } = "proposal";

        /// <summary>
        /// Text the item holds, which tells it from others.
        /// </summary>
        public string? Contains { get; set; } = null;

        /// <summary>
        /// The answer, such as approve.
        /// </summary>
        public string Option { get; set; } = "approve";

        /// <summary>
        /// Reason, or the answer in words.
        /// </summary>
        public string? Reason { get; set; } = null;

        /// <summary>
        /// The option chosen of an escalation, by its number.
        /// </summary>
        public string? Choice { get; set; } = null;
    }
}
