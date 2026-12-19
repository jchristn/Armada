namespace Armada.Server.Mcp.Tools
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Arguments of the escalation and dispute tools other than escalate.
    /// </summary>
    internal sealed class EscalationToolArgs
    {
        /// <summary>
        /// Escalation.
        /// </summary>
        public string? EscalationId { get; set; } = null;

        /// <summary>
        /// Disputed finding.
        /// </summary>
        public string? FindingId { get; set; } = null;

        /// <summary>
        /// Number of the option chosen.
        /// </summary>
        public int? Option { get; set; } = null;

        /// <summary>
        /// Answer in words.
        /// </summary>
        public string? Answer { get; set; } = null;

        /// <summary>
        /// Whether to pass the escalation up instead of answering it.
        /// </summary>
        public bool PassUp { get; set; } = false;

        /// <summary>
        /// Why it is passed up, or why a dispute is decided so.
        /// </summary>
        public string? Reason { get; set; } = null;

        /// <summary>
        /// The question rewritten for its next reader.
        /// </summary>
        public string? Question { get; set; } = null;

        /// <summary>
        /// The options rewritten for their next reader.
        /// </summary>
        public List<EscalationOption>? Options { get; set; } = null;

        /// <summary>
        /// Number of the option recommended.
        /// </summary>
        public int? Recommendation { get; set; } = null;

        /// <summary>
        /// Language the question is written in.
        /// </summary>
        public string? Language { get; set; } = null;

        /// <summary>
        /// Decision of a dispute.
        /// </summary>
        public DisputeDecisionEnum? Decision { get; set; } = null;
    }
}
