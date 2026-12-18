namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// What the server found for one evidence id a retune cites.
    /// </summary>
    public class RetuneEvidenceCheck
    {
        /// <summary>
        /// The id as cited.
        /// </summary>
        public string Id { get; set; } = "";

        /// <summary>
        /// mission, stage_outcome, stage_submission, memory or unknown.
        /// </summary>
        public string Kind { get; set; } = "";

        /// <summary>
        /// Whether the record exists in the tenant.
        /// </summary>
        public bool Found { get; set; } = false;

        /// <summary>
        /// Whether the record concerns the employee being retuned.
        /// </summary>
        public bool ConcernsEmployee { get; set; } = false;

        /// <summary>
        /// For a failure: whether the employee failed the same way again since. Null when it does not apply.
        /// </summary>
        public bool? Recurred { get; set; } = null;

        /// <summary>
        /// What the record is, in a few words.
        /// </summary>
        public string? Detail { get; set; } = null;
    }
}
