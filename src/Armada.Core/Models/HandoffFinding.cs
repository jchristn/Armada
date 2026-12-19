namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// One numbered finding a stage handed to the next stage: where it is, how much it blocks, and the required fix.
    /// </summary>
    public class HandoffFinding
    {
        #region Public-Members

        /// <summary>
        /// Position of the finding in the artifact, starting at 1.
        /// </summary>
        public int Number { get; set; } = 1;

        /// <summary>
        /// Affected file (repository-relative as the stage wrote it), or null.
        /// </summary>
        public string? File { get; set; } = null;

        /// <summary>
        /// Whether it was read from the Affected Case section, which names the case behind the block and may only repeat a
        /// finding. Not stored.
        /// </summary>
        internal bool FromAffectedCase { get; set; } = false;

        /// <summary>
        /// Affected line, or null.
        /// </summary>
        public int? Line { get; set; } = null;

        /// <summary>
        /// How much the finding blocks the work.
        /// </summary>
        public HandoffFindingSeverityEnum Severity { get; set; } = HandoffFindingSeverityEnum.Unknown;

        /// <summary>
        /// The finding as the stage reported it (scenario, violated requirement, expected and actual behavior).
        /// </summary>
        public string Summary { get; set; } = "";

        /// <summary>
        /// The correction the stage required, or null when it named none.
        /// </summary>
        public string? RequiredFix { get; set; } = null;

        /// <summary>
        /// The finding's own record (fnd_), where its state, answer and history are; null in an artifact of schema version 1
        /// and for a finding that has no record. The text here is the finding as it was handed on.
        /// </summary>
        public string? FindingId { get; set; } = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public HandoffFinding()
        {
        }

        #endregion
    }
}
