namespace Test.Shared.Infrastructure.Scenarios
{
    using System.Collections.Generic;

    /// <summary>
    /// One step: one thing that starts work, and how each employee that runs plays its part. The step is over when every part was played and nothing is running or waiting.
    /// </summary>
    public sealed class ScenarioStep
    {
        /// <summary>
        /// What the step shows, for the reader and for the failure message.
        /// </summary>
        public string Title { get; set; } = "";

        /// <summary>
        /// Executive a person writes to.
        /// </summary>
        public string? Ask { get; set; } = null;

        /// <summary>
        /// What the person writes, or the note of a wake.
        /// </summary>
        public string? Text { get; set; } = null;

        /// <summary>
        /// Part of the answer the person reads.
        /// </summary>
        public string? Answer { get; set; } = null;

        /// <summary>
        /// Title of a standing order that a person wakes now.
        /// </summary>
        public string? Wake { get; set; } = null;

        /// <summary>
        /// A delivery that arrives from outside.
        /// </summary>
        public ScenarioDelivery? Delivery { get; set; } = null;

        /// <summary>
        /// An answer a person gives in Needs You.
        /// </summary>
        public ScenarioDecision? Decide { get; set; } = null;

        /// <summary>
        /// A release that a person starts and whose version they approve.
        /// </summary>
        public ScenarioRelease? Release { get; set; } = null;

        /// <summary>
        /// The parts, in order for each employee.
        /// </summary>
        public List<ScenarioPart> Parts { get; set; } = new List<ScenarioPart>();
    }
}
