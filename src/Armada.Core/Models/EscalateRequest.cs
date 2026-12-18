namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// A question an employee raises to its manager.
    /// </summary>
    public class EscalateRequest
    {
        /// <summary>
        /// The question. Required.
        /// </summary>
        public string? Question { get; set; } = null;

        /// <summary>
        /// What the answer needs to know, or null.
        /// </summary>
        public string? Context { get; set; } = null;

        /// <summary>
        /// Up to six choices. None for an open question.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems, Reason = "At most six options")]
        public List<EscalationOption> Options { get; set; } = new List<EscalationOption>();

        /// <summary>
        /// The option you recommend, counted from 1. Required when there are options.
        /// </summary>
        public int? Recommendation { get; set; } = null;

        /// <summary>
        /// How much it matters.
        /// </summary>
        public EscalationSeverityEnum Severity { get; set; } = EscalationSeverityEnum.Normal;

        /// <summary>
        /// Whether the work waits for the answer. A mission then ends its run and starts again with the answer.
        /// </summary>
        public bool Blocking { get; set; } = false;

        /// <summary>
        /// The language the question is written in, for example de. Needed only when the answer says so.
        /// </summary>
        public string? Language { get; set; } = null;
    }
}
