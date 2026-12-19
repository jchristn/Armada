namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// Passing an escalation up.
    /// </summary>
    public class EscalationPassUpRequest
    {
        /// <summary>
        /// Why you cannot settle it. Required.
        /// </summary>
        public string? Reason { get; set; } = null;

        /// <summary>
        /// The question rewritten for its next reader, or null to keep it.
        /// </summary>
        public string? Question { get; set; } = null;

        /// <summary>
        /// The options rewritten, or null to keep them.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems, Reason = "At most six options")]
        public List<EscalationOption>? Options { get; set; } = null;

        /// <summary>
        /// The option you recommend, counted from 1, or null to keep it.
        /// </summary>
        public int? Recommendation { get; set; } = null;

        /// <summary>
        /// The language you wrote them in, or null to keep it.
        /// </summary>
        public string? Language { get; set; } = null;
    }
}
