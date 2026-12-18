namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// What the Agent Card lint found (AG-3.10): a missing description, a skill with no example, a card over the size limit.
    /// </summary>
    public class AgentCardLint
    {
        /// <summary>
        /// True when nothing was found.
        /// </summary>
        public bool Passed { get; set; } = true;

        /// <summary>
        /// Size of the card's JSON in bytes.
        /// </summary>
        public int SizeBytes { get; set; } = 0;

        /// <summary>
        /// The largest card the lint passes, in bytes.
        /// </summary>
        public int LimitBytes { get; set; } = 0;

        /// <summary>
        /// Findings, in the order of the card.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<AgentCardLintFinding> Findings { get; set; } = new List<AgentCardLintFinding>();
    }
}
